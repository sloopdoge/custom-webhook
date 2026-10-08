using System.Linq.Expressions;
using Microsoft.AspNetCore.Components;

namespace webhook.sample.Components.Shared;

public partial class JsonEditor
{
    [Parameter, EditorRequired] public string Id { get; set; } = "";
    [Parameter, EditorRequired] public string Label { get; set; } = "";
    [Parameter] public string? Value { get; set; }
    [Parameter] public EventCallback<string?> ValueChanged { get; set; }
    [Parameter] public Expression<Func<string?>>? ValueExpression { get; set; }
    [Parameter] public int Rows { get; set; } = 9;
}