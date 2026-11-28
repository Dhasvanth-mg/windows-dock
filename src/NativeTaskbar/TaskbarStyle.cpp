#include "Connection.h"
#undef GetCurrentTime
#include "TaskbarStyle.h"

#include <winrt/Windows.UI.Text.h>
#include <winrt/Windows.UI.Xaml.Automation.h>
#include <winrt/Windows.UI.Xaml.Controls.Primitives.h>
#include <winrt/Windows.UI.Xaml.Data.h>
#include <winrt/Windows.UI.Xaml.Input.h>
#include <winrt/Windows.UI.Xaml.Shapes.h>
#include <winrt/Windows.UI.ViewManagement.h>
#include <winrt/Windows.Devices.Input.h>
#include <winrt/Windows.UI.Input.h>
#include <algorithm>
#include <cmath>

namespace media = xaml::Media;
namespace shapes = xaml::Shapes;
using winrt::Windows::UI::Color;
using xaml::FrameworkElement;
using controls::Grid;

namespace
{
    media::SolidColorBrush Solid(uint8_t alpha, uint8_t red, uint8_t green, uint8_t blue)
    {
        return media::SolidColorBrush(Color{alpha, red, green, blue});
    }
}

TaskbarStyle::TaskbarStyle(Grid const& root, winrt::handle const& dashboard, DWORD controllerPid)
    : root(root), dashboard(dashboard.get()),
      launcherEvent(OpenEventW(EVENT_MODIFY_STATE, FALSE, SessionName(controllerPid, L"OpenLauncher").c_str())),
      warmEvent(OpenEventW(EVENT_MODIFY_STATE, FALSE, SessionName(controllerPid, L"WarmDashboard").c_str())),
      hideEvent(OpenEventW(EVENT_MODIFY_STATE, FALSE, SessionName(controllerPid, L"HidePanel").c_str())),
      panelVisibleEvent(OpenEventW(SYNCHRONIZE, FALSE, SessionName(controllerPid, L"PanelVisible").c_str())),
      agentEvent(OpenEventW(EVENT_MODIFY_STATE, FALSE, SessionName(controllerPid, L"Agent").c_str())),
      completionEvent(OpenEventW(SYNCHRONIZE, FALSE, SessionName(controllerPid, L"AgentCompletion").c_str())),
      agentMapping(OpenFileMappingW(FILE_MAP_WRITE, FALSE, SessionName(controllerPid, L"AgentGrid").c_str())),
      agentState(agentMapping ? static_cast<AgentGridState*>(MapViewOfFile(agentMapping.get(), FILE_MAP_WRITE,
          0, 0, sizeof(AgentGridState))) : nullptr)
{
    hold = std::make_unique<TaskbarHold>(controllerPid);
    inspectionControllerPid = controllerPid;
    inspectionMapping = winrt::handle(CreateFileMappingW(INVALID_HANDLE_VALUE, nullptr, PAGE_READWRITE, 0,
        sizeof(TaskbarInspection), SessionName(controllerPid, L"Inspection").c_str()));
    if (inspectionMapping)
        inspection.reset(static_cast<TaskbarInspection*>(MapViewOfFile(inspectionMapping.get(), FILE_MAP_ALL_ACCESS,
            0, 0, sizeof(TaskbarInspection))));
}

TaskbarStyle::~TaskbarStyle()
{
    hold.reset();
    Restore();
}

FrameworkElement TaskbarStyle::Find(xaml::DependencyObject const& root, std::wstring_view name)
{
    if (auto element = root.try_as<FrameworkElement>(); element && element.Name() == name)
        return element;
    const auto count = media::VisualTreeHelper::GetChildrenCount(root);
    for (int index = 0; index < count; ++index)
        if (auto match = Find(media::VisualTreeHelper::GetChild(root, index), name))
            return match;
    return nullptr;
}

void TaskbarStyle::Apply(FrameworkElement const& apps, FrameworkElement const& tray)
{
    const auto background = Find(apps, L"BackgroundFill");
    const auto stroke = Find(apps, L"BackgroundStroke");
    const auto trayContents = Find(tray, L"SystemTrayFrameGrid");
    if (!background || !stroke || !trayContents || root.ActualWidth() < 400 || root.ActualHeight() > 88)
        throw winrt::hresult_error(E_NOTIMPL);

    const auto columns = root.ColumnDefinitions();
    for (const auto& column : columns)
        originalColumns.push_back(column);

    appFrame = winrt::make_weak(apps);
    trayFrame = winrt::make_weak(tray);
    if (auto repeater = Find(apps, L"TaskbarFrameRepeater"))
        originalItems = media::VisualTreeHelper::GetChildrenCount(repeater);
    columnsChanged = true;
    columns.Clear();
    for (const auto unit : {xaml::GridUnitType::Star, xaml::GridUnitType::Auto,
        xaml::GridUnitType::Auto, xaml::GridUnitType::Auto, xaml::GridUnitType::Star})
    {
        controls::ColumnDefinition column;
        column.Width({1, unit});
        columns.Append(column);
    }

    Set(apps, Grid::ColumnProperty(), 1);
    Set(apps, Grid::ColumnSpanProperty(), 1);
    Set(apps, FrameworkElement::WidthProperty(), std::numeric_limits<double>::quiet_NaN());
    Set(apps, FrameworkElement::HorizontalAlignmentProperty(), xaml::HorizontalAlignment::Left);
    Set(apps, FrameworkElement::MarginProperty(), xaml::Thickness{10, 0, 5, 0});
    Set(apps, FrameworkElement::RequestedThemeProperty(), xaml::ElementTheme::Dark);
    Set(tray, Grid::ColumnProperty(), 3);
    Set(tray, Grid::ColumnSpanProperty(), 1);
    Set(tray, FrameworkElement::HorizontalAlignmentProperty(), xaml::HorizontalAlignment::Left);
    Set(tray, FrameworkElement::MarginProperty(), xaml::Thickness{4, 0, 10, 0});
    Set(tray, FrameworkElement::RequestedThemeProperty(), xaml::ElementTheme::Dark);

    Set(background, xaml::UIElement::OpacityProperty(), 0.0);
    Set(stroke, xaml::UIElement::OpacityProperty(), 0.0);
    if (auto edge = Find(apps, L"ScreenEdgeStroke"))
        Set(edge, xaml::UIElement::OpacityProperty(), 0.0);

    AddChrome();
    AddDashboardButton();
    AddAgentGrid();
    StyleTray(tray);

    rootSize = root.SizeChanged([this](auto&&, auto&&) { try { FitApps(); } catch (...) {} });
    traySize = tray.SizeChanged([this](auto&&, auto&&) { try { FitApps(); } catch (...) {} });
    FitApps();

    const auto repeater = Find(apps, L"TaskbarFrameRepeater");
    if (repeater)
    {
        const auto count = media::VisualTreeHelper::GetChildrenCount(repeater);
        for (int index = 0; index < count; ++index)
            if (auto indicator = Find(media::VisualTreeHelper::GetChild(repeater, index), L"RunningIndicator"))
                StyleIndicator(indicator);
    }
}

void TaskbarStyle::ApplyEmbeddedControls()
{
    root.RequestedTheme(xaml::ElementTheme::Dark);
    AddGlass(0, 1);
    AddDashboardButton();
    Grid::SetColumn(dockControls, 0);
    AddAgentGrid();
}

void TaskbarStyle::ShowEmbeddedAgents(bool visible)
{
    if (agentTray)
        agentTray.Visibility(visible ? xaml::Visibility::Visible : xaml::Visibility::Collapsed);
}

void TaskbarStyle::AddGlass(int column, int span)
{
    chrome = controls::Border();
    chrome.Name(L"WindowsDockGlass");
    chrome.IsHitTestVisible(false);
    chrome.CornerRadius({15, 15, 15, 15});
    chrome.Margin({0, 1, 0, 2});
    chrome.BorderThickness({1, 1, 1, 1});
    chromeRim = Solid(78, 240, 237, 231);
    chrome.BorderBrush(chromeRim);
    media::AcrylicBrush glass;
    glass.BackgroundSource(media::AcrylicBackgroundSource::Backdrop);
    glass.TintColor(Color{255, 31, 30, 29});
    glass.TintOpacity(0.38);
    glass.TintLuminosityOpacity(0.54);
    glass.FallbackColor(Color{255, 28, 27, 26});
    chrome.Background(glass);
    // Bound the backdrop brightness behind the light tray icons and clock.
    controls::Border shade;
    shade.Background(Solid(132, 15, 14, 13));
    shade.CornerRadius({14, 14, 14, 14});
    chrome.Child(shade);

    Grid::SetColumn(chrome, column);
    Grid::SetColumnSpan(chrome, span);
    controls::Canvas::SetZIndex(chrome, -1);
    root.Children().InsertAt(0, chrome);
}

void TaskbarStyle::AddChrome()
{
    AddGlass(1, 3);
    divider = controls::Border();
    divider.Width(1);
    divider.Height(20);
    divider.HorizontalAlignment(xaml::HorizontalAlignment::Left);
    divider.VerticalAlignment(xaml::VerticalAlignment::Center);
    divider.Margin({1, 0, 0, 0});
    divider.Background(Solid(61, 228, 225, 219));
    divider.IsHitTestVisible(false);
    Grid::SetColumn(divider, 2);
    root.Children().Append(divider);

    trayDivider = controls::Border();
    trayDivider.Width(1);
    trayDivider.Height(20);
    trayDivider.HorizontalAlignment(xaml::HorizontalAlignment::Right);
    trayDivider.VerticalAlignment(xaml::VerticalAlignment::Center);
    trayDivider.Background(divider.Background());
    trayDivider.IsHitTestVisible(false);
    Grid::SetColumn(trayDivider, 2);
    root.Children().Append(trayDivider);
}

void TaskbarStyle::PulseCompletion()
{
    if (!chromeRim || !agentMotion)
        return;
    namespace motion = media::Animation;
    if (completionPulse)
        completionPulse.Stop();
    motion::ColorAnimation glow;
    glow.EnableDependentAnimation(true);
    glow.To(winrt::box_value(Color{225, 164, 247, 201}).as<winrt::Windows::Foundation::IReference<Color>>());
    glow.Duration(xaml::Duration{std::chrono::milliseconds(440), xaml::DurationType::TimeSpan});
    glow.AutoReverse(true);
    glow.FillBehavior(motion::FillBehavior::Stop);
    motion::Storyboard::SetTarget(glow, chromeRim);
    motion::Storyboard::SetTargetProperty(glow, L"Color");
    completionPulse = motion::Storyboard();
    completionPulse.Children().Append(glow);
    completionPulse.Begin();
}

void TaskbarStyle::AddDashboardButton()
{
    dashboardButton = controls::Button();
    dashboardButton.Name(L"WindowsDockDashboard");
    dashboardButton.Width(38);
    dashboardButton.Height(38);
    dashboardButton.Margin({7, 0, 4, 1});
    dashboardButton.Padding({0, 0, 0, 0});
    dashboardButton.Background(Solid(0, 0, 0, 0));
    dashboardButton.BorderThickness({0, 0, 0, 0});
    dashboardButton.CornerRadius({9, 9, 9, 9});
    dashboardButton.HorizontalAlignment(xaml::HorizontalAlignment::Center);
    dashboardButton.VerticalAlignment(xaml::VerticalAlignment::Center);
    dashboardButton.RequestedTheme(xaml::ElementTheme::Dark);
    xaml::Automation::AutomationProperties::SetName(dashboardButton, L"Open Windows Dock");
    xaml::Automation::AutomationProperties::SetHelpText(dashboardButton, L"Click or pull up to show Dashboard. Pull down to put it away.");
    SetDashboardIcon();
    dashboardButton.Click([event = dashboard](auto&&, auto&&) { SetEvent(event); });
    if (launcherEvent)
    {
        using xaml::Input::PointerEventHandler;
        using xaml::Input::PointerRoutedEventArgs;
        using winrt::Windows::Devices::Input::PointerDeviceType;
        struct PullState
        {
            winrt::handle signal;
            winrt::handle warm;
            winrt::handle hide;
            winrt::handle visible;
            uint32_t pointer{};
            winrt::Windows::Foundation::Point start{};
        };
        const auto pullState = std::make_shared<PullState>(PullState{std::move(launcherEvent), std::move(warmEvent), std::move(hideEvent), std::move(panelVisibleEvent)});
        dashboardButton.AddHandler(xaml::UIElement::PointerPressedEvent(), winrt::box_value(PointerEventHandler(
            [pullState](auto const& sender, PointerRoutedEventArgs const& args)
            {
                const auto point = args.GetCurrentPoint(sender.template as<controls::Button>());
                if (pullState->pointer || (args.Pointer().PointerDeviceType() == PointerDeviceType::Mouse &&
                    !point.Properties().IsLeftButtonPressed()))
                    return;
                pullState->pointer = point.PointerId();
                pullState->start = point.Position();
                if (pullState->warm)
                    SetEvent(pullState->warm.get());
            })), true);
        dashboardButton.AddHandler(xaml::UIElement::PointerMovedEvent(), winrt::box_value(PointerEventHandler(
            [pullState](auto const& sender, PointerRoutedEventArgs const& args)
            {
                const auto button = sender.template as<controls::Button>();
                const auto point = args.GetCurrentPoint(button);
                const auto pointer = args.Pointer();
                const bool pressed = pointer.PointerDeviceType() == PointerDeviceType::Mouse
                    ? point.Properties().IsLeftButtonPressed() : point.IsInContact();
                if (!pullState->pointer || point.PointerId() != pullState->pointer || !pressed)
                    return;
                const auto position = point.Position();
                const auto pull = pullState->start.Y - position.Y;
                const auto sideways = std::abs(position.X - pullState->start.X) * 1.35;
                // The button sits at the bottom of the screen, so a pull down has only a few pixels before the edge.
                // It puts the dashboard away, and only does anything while the dashboard is showing.
                const bool showing = pullState->visible && WaitForSingleObject(pullState->visible.get(), 0) == WAIT_OBJECT_0;
                const bool down = pullState->hide && showing && -pull >= 8 && -pull >= sideways;
                if (!down && (pull < 16 || pull < sideways))
                    return;
                pullState->pointer = 0;
                args.Handled(true);
                button.ReleasePointerCapture(pointer);
                SetEvent(down ? pullState->hide.get() : pullState->signal.get());
            })), true);
        const auto reset = winrt::box_value(PointerEventHandler([pullState](auto&&, PointerRoutedEventArgs const& args)
        {
            if (args.Pointer().PointerId() == pullState->pointer)
                pullState->pointer = 0;
        }));
        dashboardButton.AddHandler(xaml::UIElement::PointerReleasedEvent(), reset, true);
        dashboardButton.AddHandler(xaml::UIElement::PointerCanceledEvent(), reset, true);
        dashboardButton.AddHandler(xaml::UIElement::PointerCaptureLostEvent(), reset, true);
    }
    dockControls = controls::Grid();
    dockControls.VerticalAlignment(xaml::VerticalAlignment::Center);
    for (int index = 0; index < 2; ++index)
    {
        controls::ColumnDefinition column;
        column.Width({1, xaml::GridUnitType::Auto});
        dockControls.ColumnDefinitions().Append(column);
    }
    dockControls.Children().Append(dashboardButton);
    Grid::SetColumn(dockControls, 2);
    root.Children().Append(dockControls);
}

void TaskbarStyle::StyleTray(FrameworkElement const& tray)
{
    const auto time = Find(tray, L"TimeInnerTextBlock").try_as<controls::TextBlock>();
    const auto date = Find(tray, L"DateInnerTextBlock").try_as<controls::TextBlock>();
    if (time)
    {
        Set(time, controls::TextBlock::FontWeightProperty(), winrt::Windows::UI::Text::FontWeight{600});
        Set(time, controls::TextBlock::FontSizeProperty(), 13.0);
        Set(time, controls::TextBlock::ForegroundProperty(), Solid(255, 249, 247, 243));
    }
    if (date)
    {
        Set(date, controls::TextBlock::FontSizeProperty(), 10.0);
        Set(date, controls::TextBlock::ForegroundProperty(), Solid(255, 224, 221, 216));
    }
    for (const auto name : {L"ControlCenterButton", L"NotificationCenterButton", L"ChevronIconView"})
    {
        if (const auto button = Find(tray, name).try_as<controls::Control>())
            Set(button, controls::Control::CornerRadiusProperty(), xaml::CornerRadius{8, 8, 8, 8});
    }
    if (const auto clock = Find(tray, L"NotificationCenterButton"))
        if (const auto parent = media::VisualTreeHelper::GetParent(clock).try_as<Grid>())
        {
            clockDivider = controls::Border();
            clockDivider.Width(1);
            clockDivider.Height(17);
            clockDivider.HorizontalAlignment(xaml::HorizontalAlignment::Left);
            clockDivider.VerticalAlignment(xaml::VerticalAlignment::Center);
            clockDivider.Background(divider.Background());
            clockDivider.IsHitTestVisible(false);
            Grid::SetRow(clockDivider, Grid::GetRow(clock));
            Grid::SetColumn(clockDivider, Grid::GetColumn(clock));
            parent.Children().Append(clockDivider);
        }
    const auto controlCenter = Find(tray, L"ControlCenterButton");
    if (!controlCenter)
        return;
    const auto findBattery = [&](auto&& self, xaml::DependencyObject const& item) -> FrameworkElement
    {
        if (winrt::get_class_name(item) == L"SystemTray.BatteryIconContent")
            return item.try_as<FrameworkElement>();
        const auto count = media::VisualTreeHelper::GetChildrenCount(item);
        for (int index = 0; index < count; ++index)
            if (auto result = self(self, media::VisualTreeHelper::GetChild(item, index)))
                return result;
        return nullptr;
    };
    const auto battery = findBattery(findBattery, controlCenter);
    SYSTEM_POWER_STATUS power{};
    if (!battery || !GetSystemPowerStatus(&power) || power.BatteryLifePercent > 100)
        return;
    const auto parent = media::VisualTreeHelper::GetParent(battery).try_as<controls::Grid>();
    if (!parent)
        return;
    batteryBadge = controls::Grid();
    batteryBadge.Name(L"WindowsDockBattery");
    batteryBadge.Width(17);
    batteryBadge.Height(9);
    batteryBadge.IsHitTestVisible(false);
    batteryBadge.HorizontalAlignment(xaml::HorizontalAlignment::Center);
    batteryBadge.VerticalAlignment(xaml::VerticalAlignment::Center);
    controls::Border outline;
    outline.BorderBrush(Solid(230, 235, 241, 250));
    outline.BorderThickness({1, 1, 1, 1});
    outline.CornerRadius({2.5, 2.5, 2.5, 2.5});
    outline.Margin({0, 0, 2, 0});
    batteryBadge.Children().Append(outline);
    controls::Border cap;
    cap.Width(1.5);
    cap.Height(4);
    cap.HorizontalAlignment(xaml::HorizontalAlignment::Right);
    cap.VerticalAlignment(xaml::VerticalAlignment::Center);
    cap.Background(Solid(225, 235, 241, 250));
    batteryBadge.Children().Append(cap);
    batteryFill = controls::Border();
    batteryFill.Margin({2, 2, 0, 2});
    batteryFill.HorizontalAlignment(xaml::HorizontalAlignment::Left);
    batteryFill.CornerRadius({1, 1, 1, 1});
    batteryBadge.Children().Append(batteryFill);
    batteryBolt = controls::TextBlock();
    batteryBolt.Text(L"\u26A1");
    batteryBolt.FontSize(7);
    batteryBolt.HorizontalAlignment(xaml::HorizontalAlignment::Center);
    batteryBolt.VerticalAlignment(xaml::VerticalAlignment::Center);
    batteryBadge.Children().Append(batteryBolt);
    controls::Grid::SetRow(batteryBadge, controls::Grid::GetRow(battery));
    controls::Grid::SetColumn(batteryBadge, controls::Grid::GetColumn(battery));
    parent.Children().Append(batteryBadge);
    Set(battery, xaml::UIElement::OpacityProperty(), 0.0);
    RefreshBattery();
}

void TaskbarStyle::RefreshBattery()
{
    if (!batteryBadge)
        return;
    const auto tick = GetTickCount();
    if (batteryRefreshed != 0 && tick - batteryRefreshed < 15000)
        return;
    batteryRefreshed = tick;
    SYSTEM_POWER_STATUS power{};
    if (!GetSystemPowerStatus(&power) || power.BatteryLifePercent > 100 ||
        (power.BatteryLifePercent == batteryLevel && power.BatteryFlag == batteryFlags))
        return;
    batteryLevel = power.BatteryLifePercent;
    batteryFlags = power.BatteryFlag;
    const auto charging = (batteryFlags & 8) != 0;
    batteryFill.Width(11.0 * batteryLevel / 100);
    batteryFill.Background(charging ? Solid(255, 115, 227, 174) : batteryLevel <= 20
        ? Solid(255, 251, 180, 101) : Solid(240, 221, 232, 245));
    batteryBolt.Visibility(charging ? xaml::Visibility::Visible : xaml::Visibility::Collapsed);
}

void TaskbarStyle::FitApps()
{
    if (const auto apps = appFrame.get())
    {
        const auto tray = trayFrame.get();
        const auto trayWidth = tray ? tray.ActualWidth() : 0;
        const auto minimumControlsWidth = 51.0 + (agentTray ? 14.0 + std::size(agentButtons) * AgentSlotWidth : 0.0);
        const auto controlsWidth = std::max(dockControls.ActualWidth(), minimumControlsWidth);
        const auto maxWidth = std::max(120.0, root.ActualWidth() - trayWidth - controlsWidth - 38.0);
        if (apps.MaxWidth() != maxWidth)
            Set(apps, FrameworkElement::MaxWidthProperty(), maxWidth);
    }
}

void TaskbarStyle::InspectLayout()
{
    if (!inspection) return;
    const auto request = InterlockedCompareExchange(&inspection->request, 0, 0);
    if (request == InterlockedCompareExchange(&inspection->response, 0, 0)) return;
    TaskbarSnapshot next{};
    next.explorerPid = GetCurrentProcessId();
    next.controllerPid = inspectionControllerPid;
    next.originalItems = originalItems;
    try
    {
        const auto bounds = [&](FrameworkElement const& element) -> TaskbarRect
        {
            if (!element || element.Visibility() != xaml::Visibility::Visible) return {};
            const auto rect = element.TransformToVisual(root).TransformBounds({0, 0,
                static_cast<float>(element.ActualWidth()), static_cast<float>(element.ActualHeight())});
            return {rect.X, rect.Y, rect.Width, rect.Height};
        };
        next.root = {0, 0, root.ActualWidth(), root.ActualHeight()};
        const auto apps = appFrame.get();
        const auto tray = trayFrame.get();
        next.fullAppearance = columnsChanged && apps && tray && chrome;
        next.apps = bounds(apps); next.tray = bounds(tray);
        next.controls = bounds(dockControls); next.glass = bounds(chrome);
        if (auto repeater = apps ? Find(apps, L"TaskbarFrameRepeater") : nullptr)
        {
            next.items = bounds(repeater);
            const auto count = media::VisualTreeHelper::GetChildrenCount(repeater);
            for (int index = 0; index < count; ++index)
            {
                auto child = media::VisualTreeHelper::GetChild(repeater, index).try_as<FrameworkElement>();
                if (!child || child.Visibility() != xaml::Visibility::Visible || child.ActualWidth() <= 0 || child.ActualHeight() <= 0) continue;
                ++next.totalItems;
                auto area = bounds(child);
                const bool clipped = !TaskbarContains(next.root, area) || !TaskbarContains(next.apps, area) ||
                    TaskbarOverlaps(area, next.controls) || TaskbarOverlaps(area, next.tray);
                if (clipped) ++next.clippedItems;
                if (next.reportedItems < std::size(next.buttons))
                {
                    auto& item = next.buttons[next.reportedItems++];
                    wcsncpy_s(item.type, winrt::get_class_name(child).c_str(), _TRUNCATE);
                    item.bounds = area; item.clipped = clipped;
                }
            }
        }
        else next.error = ERROR_NOT_FOUND;
        if (TaskbarOverlaps(next.apps, next.controls)) ++next.overlappingRegions;
        if (TaskbarOverlaps(next.apps, next.tray)) ++next.overlappingRegions;
        if (TaskbarOverlaps(next.controls, next.tray)) ++next.overlappingRegions;
        if (!TaskbarContains(next.root, next.controls)) ++next.overlappingRegions;
        if (!TaskbarContains(next.root, next.tray)) ++next.overlappingRegions;
    }
    catch (...) { next.error = static_cast<DWORD>(winrt::to_hresult().value); }
    inspection->snapshot = next;
    InterlockedExchange(&inspection->response, request);
}

void TaskbarStyle::StyleIndicator(FrameworkElement const& element)
{
    properties.erase(std::remove_if(properties.begin(), properties.end(),
        [](const Property& saved) { return !saved.object.get(); }), properties.end());
    const auto indicator = element.try_as<shapes::Rectangle>();
    if (!indicator)
        return;
    Set(indicator, FrameworkElement::WidthProperty(), 4.0);
    Set(indicator, FrameworkElement::HeightProperty(), 4.0);
    Set(indicator, shapes::Rectangle::RadiusXProperty(), 2.0);
    Set(indicator, shapes::Rectangle::RadiusYProperty(), 2.0);
}

void TaskbarStyle::Remember(xaml::DependencyObject const& object, xaml::DependencyProperty const& property)
{
    if (std::ranges::any_of(properties, [&](const Property& saved)
        { return saved.object.get() == object && saved.property == property; }))
        return;

    xaml::Data::Binding binding{nullptr};
    if (const auto element = object.try_as<FrameworkElement>())
        if (auto expression = element.GetBindingExpression(property))
            binding = expression.ParentBinding();
    properties.push_back({winrt::make_weak(object), property, object.ReadLocalValue(property), binding});
}

void TaskbarStyle::Restore() noexcept
{
    try
    {
        if (agentTimer)
        {
            agentTimer.Stop();
            agentTimer.Tick(agentTick);
            agentTimer = nullptr;
        }
        for (auto& animation : agentAnimations)
            if (animation)
                animation.Stop();
        if (completionPulse)
            completionPulse.Stop();
        if (rootSize.value)
            root.SizeChanged(rootSize);
        if (traySize.value)
            if (auto tray = trayFrame.get())
                tray.SizeChanged(traySize);
        rootSize = {};
        traySize = {};
        for (const auto& item : {chrome.as<xaml::UIElement>(), divider.as<xaml::UIElement>(),
            trayDivider.as<xaml::UIElement>(), clockDivider.as<xaml::UIElement>(), dockControls.as<xaml::UIElement>(),
            batteryBadge.as<xaml::UIElement>()})
        {
            if (!item)
                continue;
            const auto parent = media::VisualTreeHelper::GetParent(item).try_as<Grid>();
            uint32_t position = 0;
            if (parent && parent.Children().IndexOf(item, position))
                parent.Children().RemoveAt(position);
        }
    }
    catch (...) {}

    for (auto it = properties.rbegin(); it != properties.rend(); ++it)
    {
        try
        {
            if (auto object = it->object.get())
            {
                if (it->binding)
                    xaml::Data::BindingOperations::SetBinding(object, it->property, it->binding);
                else if (it->value == xaml::DependencyProperty::UnsetValue())
                    object.ClearValue(it->property);
                else
                    object.SetValue(it->property, it->value);
            }
        }
        catch (...) {}
    }
    properties.clear();

    if (columnsChanged)
    {
        try
        {
            const auto columns = root.ColumnDefinitions();
            columns.Clear();
            for (const auto& column : originalColumns)
                columns.Append(column);
        }
        catch (...) {}
        columnsChanged = false;
    }
}
