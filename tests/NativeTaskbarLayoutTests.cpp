#include "TaskbarInspection.h"
#include <cstdio>
#include <limits>

int main()
{
    int checks = 0;
    const auto check = [&](bool result, const char* label)
    {
        ++checks;
        if (!result) { std::fprintf(stderr, "Failed: %s\n", label); return false; }
        return true;
    };
    const TaskbarRect screen{0, 0, 1440, 48}, apps{100, 0, 700, 48}, controls{810, 0, 170, 48}, tray{990, 0, 340, 48};
    if (!check(TaskbarContains(screen, apps), "apps fit")) return 1;
    if (!check(!TaskbarOverlaps(apps, controls), "controls do not cover apps")) return 1;
    if (!check(!TaskbarOverlaps(controls, tray), "tray remains separate")) return 1;
    if (!check(TaskbarContains(apps, {750, 0, 48, 48}), "last native button is inside its viewport")) return 1;
    if (!check(!TaskbarContains(apps, {780, 0, 48, 48}), "partial button clipping is detected")) return 1;
    if (!check(TaskbarOverlaps({790, 0, 48, 48}, controls), "overlay on a button is detected")) return 1;
    if (!check(!TaskbarContains(screen, {-40, 0, 48, 48}), "off-screen clipping is detected")) return 1;
    if (!check(!TaskbarContains(screen, {10, 0, 0, 48}), "zero width is not visible")) return 1;
    if (!check(!ValidTaskbarRect({0, 0, std::numeric_limits<double>::quiet_NaN(), 48}), "invalid coordinates fail closed")) return 1;
    if (!check(!TaskbarOverlaps({0, 0, 48, 48}, {48, 0, 48, 48}), "touching edges do not overlap")) return 1;
    if (!check(TaskbarContains({0, 0, 2880, 96}, {2000, 0, 680, 96}), "scaled layout is accepted")) return 1;
    std::printf("Passed %d native geometry checks.\n", checks);
    return 0;
}
