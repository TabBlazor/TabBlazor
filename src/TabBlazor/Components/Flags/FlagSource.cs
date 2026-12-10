namespace TabBlazor;

/// <summary>
/// A type whose public static <see cref="IFlagType"/> properties are flags. Add it to <see cref="TablerOptions.FlagSources"/>.
/// </summary>
public sealed class FlagSource([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] Type type)
{
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)]
    public Type Type { get; } = type;

    public static implicit operator FlagSource([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] Type type) => new(type);
}
