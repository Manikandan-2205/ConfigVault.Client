using System.ComponentModel.DataAnnotations;

namespace ConfigVault.Admin.ViewModels.Groups;

public sealed class SetGroupAccessInputModel
{
    [Range(1, int.MaxValue)]
    public int GroupId { get; set; }

    [Range(1, int.MaxValue)]
    public int ApplicationId { get; set; }

    [Range(1, int.MaxValue)]
    public int EnvironmentId { get; set; }

    [Required]
    public string Role { get; set; } = "Viewer";
}
