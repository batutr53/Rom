using BabeMacro.Core.Testing;
using BabeMacro.Macro.Tests;

var checks = new (string Name, Func<bool> Check)[]
{
    ("HP esik altinda intent uretir", MacroPolicyChecks.HpIntentIsCreatedBelowThreshold),
    ("MP esik altinda intent uretir", MacroPolicyChecks.MpIntentIsCreatedBelowThreshold),
    ("Yuksek oncelikli intent kazanir", MacroPolicyChecks.HighestPriorityIntentWins),
    ("Modul pack presetleri hazir", QaHarness.ModulePacksHavePresets),
    ("QA test profilleri saglikli", QaHarness.QaProfilesAreHealthyEnough),
    ("Profil sablonlari modullerle eslesir", QaHarness.ProfileTemplatesMatchModules),
    ("Performans advisor coklu client onerir", QaHarness.PerformanceAdvisorRecommendsMultiClientMode)
};

var failed = checks.Where(check => !check.Check()).Select(check => check.Name).ToList();
if (failed.Count == 0)
{
    Console.WriteLine("Macro policy checks passed.");
    return await PerformanceHarness.RunAsync();
}

foreach (var name in failed)
{
    Console.Error.WriteLine($"FAILED: {name}");
}

return 1;
