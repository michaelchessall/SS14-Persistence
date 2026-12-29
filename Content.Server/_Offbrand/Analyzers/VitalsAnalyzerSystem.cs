using Content.Shared._Offbrand.Analyzers;
using Content.Shared.MedicalScanner;
using Robust.Server.GameObjects;

namespace Content.Server._Offbrand.Analyzers;

public sealed partial class VitalsAnalyzerSystem : SharedVitalsAnalyzerSystem
{
    [Dependency] private readonly UserInterfaceSystem _uiSystem = default!;

    public override void UpdateScannedUser(EntityUid analyzer, EntityUid target)
    {
        if (!TryComp<VitalsAnalyzerComponent>(analyzer, out var vitalsAnalyzer))
            return;

        var maybeVitals = TakeSample(target, vitalsAnalyzer.WithWounds, vitalsAnalyzer.WithReagents);

        if (maybeVitals is not { } vitals)
            return;

        _uiSystem.ServerSendUiMessage(
            analyzer,
            HealthAnalyzerUiKey.Key,
            new VitalsAnalyzerScannedUserMessage(new VitalsAnalyzerUiState(GetNetEntity(target), vitals))
        );
    }
}
