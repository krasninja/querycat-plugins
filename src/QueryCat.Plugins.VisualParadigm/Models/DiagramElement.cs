namespace QueryCat.Plugins.VisualParadigm.Models;

public class DiagramElement : Entity
{
    public string ShapeType { get; set; } = string.Empty;

    public string DiagramId { get; set; } = string.Empty;

    public string ModelElementId { get; set; } = string.Empty;
}
