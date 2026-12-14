using Microsoft.Extensions.DependencyInjection;

namespace BlueJay.LDtk;

/// <summary>
/// Registers the LDtk services
/// </summary>
public static class ServiceCollectionExtensions
{
  /// <summary>
  /// Adds <see cref="ILDtkService"/>. It is scoped, so each view loads projects into its own event queue
  /// </summary>
  /// <param name="collection">The service collection</param>
  /// <returns>Will return the collection</returns>
  public static IServiceCollection AddBlueJayLDtk(this IServiceCollection collection)
    => collection.AddScoped<ILDtkService, LDtkService>();
}
