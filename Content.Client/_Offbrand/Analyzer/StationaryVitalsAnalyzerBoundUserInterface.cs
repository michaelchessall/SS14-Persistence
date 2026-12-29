using Content.Client._Offbrand.Examine;
using Content.Shared._Offbrand.Analyzers;
using Content.Shared.IdentityManagement;
using JetBrains.Annotations;
using Robust.Client.UserInterface;

namespace Content.Client._Offbrand.Analyzer;

[UsedImplicitly]
public sealed class StationaryVitalsAnalyzerBoundUserInterface : BoundUserInterface, IExamineEmbeddedUserInterface
{
    private VitalsAnalyzerControl? _control;

    public StationaryVitalsAnalyzerBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    public Control CreateExamineControl()
    {
        _control = new();
        Update();
        return _control;
    }

    // protected override void Open()
    // {
    //     base.Open();
    //
    //     _window = this.CreateWindow<VitalsAnalyzerWindow>();
    //     _window.Title = EntMan.GetComponent<MetaDataComponent>(Owner).EntityName;
    //     // Update();
    // }

    protected override void ReceiveMessage(BoundUserInterfaceMessage message)
    {
        if (_control == null)
            return;

        if (message is not VitalsAnalyzerScannedUserMessage cast)
            return;

        _control.Populate(cast.State);
    }

    // public override void Update()
    // {
    //     base.Update();
    //
    //     if (_control is null)
    //         return;
    //
    //     if (EntMan.TryGetComponent<AnalyzerComponent>(Owner, out var analyzer) && analyzer.ActualTarget is { } actualTarget)
    //     {
    //         _control.Update((data, actualTarget, analyzer.IsUpdating));
    //     }
    //     else
    //     {
    //         _control.Update(null);
    //     }
    // }
}
