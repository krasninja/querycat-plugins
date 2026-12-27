using System.ComponentModel;

namespace QueryCat.Plugins.VisualParadigm.Models;

public class Entity
{
    [Description("Identifier.")]
    public string Id { get; set; } = string.Empty;
}
