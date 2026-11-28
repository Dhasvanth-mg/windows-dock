#pragma once

#include <commctrl.h>
#include <winrt/Windows.UI.Xaml.Controls.h>

// The diagnostics module is pinned in Explorer. A weak root retained by that module lets a later
// controller reconnect without depending on another complete diagnostics enumeration.
struct __declspec(uuid("D138FC6B-C590-4FEA-909C-768736E83C63")) IPrimaryTaskbarRoot : IUnknown
{
    virtual HRESULT STDMETHODCALLTYPE GetRoot(::IInspectable** value) noexcept = 0;
};

inline constexpr wchar_t PrimaryTaskbarRootProperty[] = L"WindowsDock.PrimaryTaskbarRoot.D138FC6B.v1";

namespace primary_taskbar_root
{
    class Cache : public winrt::implements<Cache, IPrimaryTaskbarRoot>
    {
    public:
        Cache(HWND window, winrt::Windows::UI::Xaml::Controls::Grid const& value)
            : window(window), root(winrt::make_weak(value)) {}
        ~Cache()
        {
            if (window) RemoveWindowSubclass(window, Proc, reinterpret_cast<UINT_PTR>(this));
        }
        bool Install()
        {
            return SetWindowSubclass(window, Proc, reinterpret_cast<UINT_PTR>(this), reinterpret_cast<DWORD_PTR>(this));
        }
        HRESULT STDMETHODCALLTYPE GetRoot(::IInspectable** value) noexcept override
        {
            if (!value) return E_POINTER;
            *value = nullptr;
            if (!window || GetWindowThreadProcessId(window, nullptr) != GetCurrentThreadId()) return RPC_E_WRONG_THREAD;
            try
            {
                if (auto current = root.get()) { current.as<::IInspectable>().copy_to(value); return S_OK; }
                return S_FALSE;
            }
            catch (...) { return winrt::to_hresult(); }
        }
    private:
        static LRESULT CALLBACK Proc(HWND window, UINT message, WPARAM wParam, LPARAM lParam, UINT_PTR id, DWORD_PTR data)
        {
            auto self = reinterpret_cast<Cache*>(data);
            if (message != WM_NCDESTROY) return DefSubclassProc(window, message, wParam, lParam);
            const bool owned = GetPropW(window, PrimaryTaskbarRootProperty) == reinterpret_cast<HANDLE>(static_cast<IPrimaryTaskbarRoot*>(self));
            if (owned) RemovePropW(window, PrimaryTaskbarRootProperty);
            RemoveWindowSubclass(window, Proc, id);
            self->window = nullptr;
            const auto result = DefSubclassProc(window, message, wParam, lParam);
            if (owned) self->Release();
            return result;
        }
        HWND window;
        winrt::weak_ref<winrt::Windows::UI::Xaml::Controls::Grid> root;
    };
}

inline winrt::Windows::UI::Xaml::Controls::Grid CachedPrimaryTaskbarRoot(HWND taskbar)
{
    using winrt::Windows::UI::Xaml::Controls::Grid;
    if (!taskbar || GetWindowThreadProcessId(taskbar, nullptr) != GetCurrentThreadId()) return nullptr;
    auto value = reinterpret_cast<IPrimaryTaskbarRoot*>(GetPropW(taskbar, PrimaryTaskbarRootProperty));
    if (!value) return nullptr;
    winrt::Windows::Foundation::IInspectable root{nullptr};
    if (value->GetRoot(reinterpret_cast<::IInspectable**>(winrt::put_abi(root))) != S_OK) return nullptr;
    return root.try_as<Grid>();
}

inline void RememberPrimaryTaskbarRoot(HWND taskbar, winrt::Windows::UI::Xaml::Controls::Grid const& root)
{
    if (!taskbar || !root || GetWindowThreadProcessId(taskbar, nullptr) != GetCurrentThreadId()) return;
    if (CachedPrimaryTaskbarRoot(taskbar) == root) return;
    auto next = winrt::make_self<primary_taskbar_root::Cache>(taskbar, root);
    if (!next->Install()) return;
    auto previous = reinterpret_cast<IPrimaryTaskbarRoot*>(GetPropW(taskbar, PrimaryTaskbarRootProperty));
    auto pointer = next.as<IPrimaryTaskbarRoot>();
    if (!SetPropW(taskbar, PrimaryTaskbarRootProperty, reinterpret_cast<HANDLE>(pointer.get()))) return;
    pointer.detach();
    if (previous) previous->Release();
}
