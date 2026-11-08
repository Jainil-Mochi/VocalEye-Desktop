using VocalEye.Desktop.Core.Approvals;
using VocalEye.Desktop.Core.DTOs;

namespace VocalEye.Desktop.App.ViewModels;

public sealed class ToolInfoViewModel
{
    public ToolInfoViewModel(ToolDto dto)
    {
        Name = dto.Name;
        DisplayName = ToolDisplay.Name(dto.Name);
        Description = dto.Description ?? string.Empty;
        var risk = ToolRiskExtensions.Parse(dto.Risk);
        Risk = risk == ToolRisk.Unknown ? ToolRiskExtensions.DefaultFor(dto.Name) : risk;
    }

    public string Name { get; }
    public string DisplayName { get; }
    public string Description { get; }
    public ToolRisk Risk { get; }
    public string RiskKey => Risk.ToString();
    public string RiskLabel => Risk.Label();
    public string ApprovalNote => Risk == ToolRisk.ReadOnly ? "Runs without asking" : "Asks you first";
}
