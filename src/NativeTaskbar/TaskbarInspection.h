#pragma once

#include <windows.h>
#include <cmath>
#include <cstdint>

struct TaskbarRect { double x{}, y{}, width{}, height{}; };

inline bool ValidTaskbarRect(TaskbarRect const& value)
{
    return std::isfinite(value.x) && std::isfinite(value.y) && std::isfinite(value.width) &&
        std::isfinite(value.height) && value.width > 0 && value.height > 0;
}

inline bool TaskbarContains(TaskbarRect const& outer, TaskbarRect const& inner)
{
    return ValidTaskbarRect(outer) && ValidTaskbarRect(inner) && inner.x >= outer.x - 1 && inner.y >= outer.y - 1 &&
        inner.x + inner.width <= outer.x + outer.width + 1 && inner.y + inner.height <= outer.y + outer.height + 1;
}

inline bool TaskbarOverlaps(TaskbarRect const& left, TaskbarRect const& right)
{
    return ValidTaskbarRect(left) && ValidTaskbarRect(right) &&
        left.x + left.width > right.x + 1 && right.x + right.width > left.x + 1 &&
        left.y + left.height > right.y + 1 && right.y + right.height > left.y + 1;
}

struct TaskbarButtonInspection
{
    wchar_t type[96]{};
    TaskbarRect bounds{};
    bool clipped{};
};

struct TaskbarSnapshot
{
    DWORD schema{1}, error{}, explorerPid{}, controllerPid{};
    DWORD totalItems{}, reportedItems{}, clippedItems{}, overlappingRegions{};
    DWORD originalItems{};
    bool fullAppearance{};
    TaskbarRect root{}, apps{}, controls{}, tray{}, glass{}, items{};
    TaskbarButtonInspection buttons[64]{};
};

struct TaskbarInspection
{
    volatile LONG request{};
    volatile LONG response{};
    TaskbarSnapshot snapshot{};
};

struct UnmapTaskbarInspection
{
    void operator()(TaskbarInspection* value) const noexcept { if (value) UnmapViewOfFile(value); }
};
