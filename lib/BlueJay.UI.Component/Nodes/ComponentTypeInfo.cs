using BlueJay.UI.Component.Attributes;
using BlueJay.UI.Component.Reactivity;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.Concurrent;
using System.Reflection;

namespace BlueJay.UI.Component.Nodes
{
  /// <summary>
  /// What building a component needs to know about its type: its props, what it provides, what it injects and how to
  /// create it. Worked out once per type with reflection, since a list builds the same component many times
  /// </summary>
  internal sealed class ComponentTypeInfo
  {
    /// <summary>
    /// The info of every component type seen so far
    /// </summary>
    private static readonly ConcurrentDictionary<Type, ComponentTypeInfo> _types = new ConcurrentDictionary<Type, ComponentTypeInfo>();

    /// <summary>
    /// The <c>Value</c> property of every reactive property type seen so far
    /// </summary>
    private static readonly ConcurrentDictionary<Type, PropertyInfo?> _valueProperties = new ConcurrentDictionary<Type, PropertyInfo?>();

    /// <summary>
    /// The fields marked with <see cref="PropAttribute"/>
    /// </summary>
    public readonly (FieldInfo Field, PropAttribute Prop, bool IsReactive)[] Props;

    /// <summary>
    /// The members marked with <see cref="ProvideAttribute"/>, methods with the delegate type they are provided as
    /// </summary>
    public readonly (MemberInfo Member, Type? DelegateType)[] Providers;

    /// <summary>
    /// The fields and properties marked with <see cref="InjectAttribute"/>
    /// </summary>
    public readonly MemberInfo[] Injections;

    /// <summary>
    /// Creates the component, its constructor arguments coming from the service provider
    /// </summary>
    public readonly ObjectFactory Create;

    /// <summary>
    /// Constructor to work out the info of a component type
    /// </summary>
    /// <param name="type">The component type</param>
    private ComponentTypeInfo(Type type)
    {
      Props = type.GetFields()
        .Select(x => (Field: x, Prop: x.GetCustomAttribute<PropAttribute>()!, IsReactive: typeof(IReactiveProperty).IsAssignableFrom(x.FieldType)))
        .Where(x => x.Prop != null)
        .ToArray();

      var members = type.GetMembers();
      Providers = members
        .Where(x => x.GetCustomAttribute<ProvideAttribute>() != null)
        .Select(x => (Member: x, DelegateType: x is MethodInfo method ? DelegateTypeOf(method) : null))
        .ToArray();
      Injections = members
        .Where(x => x.GetCustomAttribute<InjectAttribute>() != null)
        .ToArray();

      Create = ActivatorUtilities.CreateFactory(type, Type.EmptyTypes);
    }

    /// <summary>
    /// Gets the info of a component type, working it out the first time
    /// </summary>
    /// <param name="type">The component type</param>
    /// <returns>Will return the info of the type</returns>
    public static ComponentTypeInfo Of(Type type)
      => _types.GetOrAdd(type, x => new ComponentTypeInfo(x));

    /// <summary>
    /// Sets the value of a reactive property whose value type is not known here
    /// </summary>
    /// <param name="reactive">The reactive property, nothing is done when it is null</param>
    /// <param name="value">The value to set</param>
    public static void SetReactiveValue(object? reactive, object? value)
    {
      if (reactive == null)
        return;
      _valueProperties.GetOrAdd(reactive.GetType(), x => x.GetProperty("Value"))?.SetValue(reactive, value);
    }

    /// <summary>
    /// The <c>Func</c> type a provided method is handed out as
    /// </summary>
    private static Type DelegateTypeOf(MethodInfo method)
    {
      var parameters = method.GetParameters().Select(x => x.ParameterType).ToList();
      parameters.Add(method.ReturnType);
      return parameters.ToFuncType();
    }
  }
}
