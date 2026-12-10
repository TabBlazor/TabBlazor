using System;
using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;

namespace TabBlazor;

internal static class FormValidatorHost
{
    public static RenderFragment Render(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] Type componentType,
        Action<object> captureInstance) => builder =>
    {
        builder.OpenComponent(0, componentType);
        builder.AddComponentReferenceCapture(1, captureInstance);
        builder.CloseComponent();
    };
}
