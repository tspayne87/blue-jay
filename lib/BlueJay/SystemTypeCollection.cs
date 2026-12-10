using System.Diagnostics.CodeAnalysis;
using BlueJay.Component.System.Interfaces;

namespace BlueJay
{
  /// <summary>
  /// The systems that have been added to a view's scope, along with the listener subscription each one owns
  /// </summary>
  /// <remarks>
  /// This is scoped to the view, so disposing the view's scope unsubscribes and disposes every system in it.
  /// </remarks>
  internal class SystemTypeCollection : IDisposable
  {
    /// <summary>
    /// A system that has been added and the subscription that drives its update, if any
    /// </summary>
    /// <param name="System">The system instance</param>
    /// <param name="Subscription">The update listener subscription, null if the system does not update</param>
    internal sealed record Registration(ISystem System, IDisposable? Subscription);

    /// <summary>
    /// The registered systems by their type
    /// </summary>
    private readonly Dictionary<Type, Registration> _systems = new Dictionary<Type, Registration>();

    /// <summary>
    /// Determines if a system type has already been added
    /// </summary>
    /// <param name="type">The system type</param>
    /// <returns>Will return true if the system has been added</returns>
    public bool Contains(Type type) => _systems.ContainsKey(type);

    /// <summary>
    /// Records a system that has been added
    /// </summary>
    /// <param name="type">The system type</param>
    /// <param name="registration">The system and its subscription</param>
    public void Add(Type type, Registration registration) => _systems.Add(type, registration);

    /// <summary>
    /// Removes a system's registration
    /// </summary>
    /// <param name="type">The system type</param>
    /// <param name="registration">The registration that was removed</param>
    /// <returns>Will return true if the system had been added</returns>
    public bool Remove(Type type, [NotNullWhen(true)] out Registration? registration)
      => _systems.Remove(type, out registration);

    /// <summary>
    /// Unsubscribes and disposes every system that was added
    /// </summary>
    public void Dispose()
    {
      foreach (var registration in _systems.Values)
        Release(registration);
      _systems.Clear();
    }

    /// <summary>
    /// Unsubscribes a system's listener and disposes the system if it is disposable
    /// </summary>
    /// <param name="registration">The registration to release</param>
    internal static void Release(Registration registration)
    {
      registration.Subscription?.Dispose();
      (registration.System as IDisposable)?.Dispose();
    }
  }
}
