using Antlr4.Runtime;
using BlueJay.Core;
using BlueJay.Core.Container;
using BlueJay.UI.Component.Attributes;
using BlueJay.UI.Component.Elements;
using BlueJay.Utils;
using System.Collections.Concurrent;

namespace BlueJay.UI.Component.Language
{
  /// <summary>
  /// Parses each JayTML template once and keeps the result. A template is turned into an element tree with compiled
  /// expressions, which is the slow part of building a component, and none of it depends on the component instance: the
  /// expressions take the component as a parameter. Every use of a component builds its own node tree from the shared
  /// element tree, see <see cref="UIElement.GenerateShadowTree"/>
  /// </summary>
  internal class JayTMLTemplateCache
  {
    /// <summary>
    /// The content manager the style callbacks load nine patches from
    /// </summary>
    private readonly IContentManagerContainer _content;

    /// <summary>
    /// The parsed templates by component type and template text, null when the template has no root element
    /// </summary>
    private readonly ConcurrentDictionary<(Type Type, string Xml), UIElement?> _templates = new ConcurrentDictionary<(Type Type, string Xml), UIElement?>();

    /// <summary>
    /// The nine patches styles use, by asset name. Every element using an asset shares one nine patch
    /// </summary>
    private readonly ConcurrentDictionary<string, NinePatch> _ninePatches = new ConcurrentDictionary<string, NinePatch>();

    /// <summary>
    /// Constructor to build out the cache
    /// </summary>
    /// <param name="content">The content manager the style callbacks load nine patches from</param>
    public JayTMLTemplateCache(IContentManagerContainer content)
    {
      _content = content;
    }

    /// <summary>
    /// Gets the parsed template of a component from its <see cref="ViewAttribute"/>
    /// </summary>
    /// <param name="componentType">The component the template belongs to</param>
    /// <returns>Will return the root element of the template, null when it has none</returns>
    public UIElement? Get(Type componentType)
    {
      var view = Attribute.GetCustomAttribute(componentType, typeof(ViewAttribute)) as ViewAttribute;
      return Get(componentType, view?.XML ?? string.Empty);
    }

    /// <summary>
    /// Gets a parsed template, parsing it the first time it is asked for
    /// </summary>
    /// <param name="componentType">The component the expressions in the template are bound to</param>
    /// <param name="xml">The JayTML template</param>
    /// <returns>Will return the root element of the template, null when it has none</returns>
    public UIElement? Get(Type componentType, string xml)
      => _templates.GetOrAdd((componentType, xml), key => Parse(key.Type, key.Xml));

    /// <summary>
    /// Gets the nine patch for a texture, loading it the first time it is asked for
    /// </summary>
    /// <param name="assetName">The texture asset the nine patch is made from</param>
    /// <returns>Will return the shared nine patch</returns>
    public NinePatch GetNinePatch(string assetName)
      => _ninePatches.GetOrAdd(assetName, name => new NinePatch(_content.Load<ITexture2DContainer>(name)));

    /// <summary>
    /// Parses a template into an element tree
    /// </summary>
    private UIElement? Parse(Type componentType, string xml)
    {
      var components = Attribute.GetCustomAttribute(componentType, typeof(ComponentAttribute)) as ComponentAttribute;
      var lexer = new JayTMLLexer(new AntlrInputStream(xml.Trim()));
      var parser = new JayTMLParser(new CommonTokenStream(lexer));

      var visitor = new JayTMLVisitor(_content, this, componentType, components?.Components ?? new List<Type>());
      return visitor.Visit(parser.document()) as UIElement;
    }
  }
}
