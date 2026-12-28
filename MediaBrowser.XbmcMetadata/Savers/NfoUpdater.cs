using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace MediaBrowser.XbmcMetadata.Savers;

/// <summary>
/// Changes single entries of an NFO and leaves the rest as it is, including comments and indentation.
/// </summary>
internal sealed class NfoUpdater
{
    /// <summary>
    /// Entries the parser reads into the same field, by the name of the field.
    /// </summary>
    private static readonly Dictionary<string, string> _fields = new(StringComparer.Ordinal)
    {
        ["localtitle"] = "title",
        ["name"] = "title",
        ["sortname"] = "sorttitle",
        ["review"] = "plot",
        ["biography"] = "plot",
        ["credits"] = "writer",
        ["releasedate"] = "premiered",
        ["aired"] = "premiered",
        ["formed"] = "premiered",
        ["style"] = "tag",
        ["communityrating"] = "rating",
        ["displayepisode"] = "airsbefore_episode",
        ["displayafterseason"] = "airsafter_season",
        ["displayseason"] = "airsbefore_season"
    };

    /// <summary>
    /// The fields that describe the title and are therefore replaced when another one was picked.
    /// </summary>
    private static readonly string[] _titleFields =
    [
        "title", "originaltitle", "originallanguage", "plot", "outline", "tagline", "year", "premiered", "enddate",
        "mpaa", "customrating", "ratings", "rating", "criticrating", "genre", "tag", "studio", "country", "trailer",
        "director", "writer", "actor", "status", "showtitle", "episodeguide", "album", "artist", "art", "thumb", "fanart"
    ];

    /// <summary>
    /// The entries that no edit in Jellyfin changes.
    /// </summary>
    private static readonly HashSet<string> _untouched = new(StringComparer.Ordinal)
    {
        "set", "edition", "userrating", "isuserfavorite", "playcount", "watched", "lastplayed", "resume"
    };

    /// <summary>
    /// The entries that are only written if the file already has them, because the parser does not read them.
    /// </summary>
    private static readonly HashSet<string> _onlyExisting = new(StringComparer.Ordinal) { "outline", "episodeguide", "art" };

    private static readonly HashSet<string> _knownIds = new(StringComparer.Ordinal)
    {
        "imdbid", "imdb_id", "tmdbid", "tvdbid", "tvrageid", "tvcomid", "zap2itid", "rottentomatoesid",
        "collectionnumber", "tmdbcolid", "tmdbcol", "audiodbartistid", "audiodbalbumid", "musicbrainzartistid",
        "musicbrainzalbumartistid", "musicbrainzalbumid", "musicbrainzreleasegroupid"
    };

    private readonly XElement _root;
    private readonly string _indent;
    private bool _isChanged;

    private NfoUpdater(XElement root)
    {
        _root = root;
        _indent = GetIndent(root);
    }

    /// <summary>
    /// Changes the entries of an NFO.
    /// </summary>
    /// <param name="nfo">The content of the NFO.</param>
    /// <param name="previous">The entries before an edit, or null if the item was identified.</param>
    /// <param name="current">The entries now.</param>
    /// <returns>The new content.</returns>
    /// <exception cref="XmlException">The file is not valid XML, for example because it holds several episodes.</exception>
    public static string Update(string nfo, XElement? previous, XElement current)
    {
        var (xml, tail) = Split(nfo, current.Name.LocalName);

        XDocument document;
        using (var reader = XmlReader.Create(new StringReader(xml), new XmlReaderSettings { CheckCharacters = false }))
        {
            document = XDocument.Load(reader, LoadOptions.PreserveWhitespace);
        }

        var updater = new NfoUpdater(document.Root!);
        if (previous is null)
        {
            updater.ReplaceTitle(current);

            // The parser reads the ids of links after the XML
            if (tail.Contains("://", StringComparison.Ordinal))
            {
                tail = string.Empty;
            }
        }
        else
        {
            updater.ReplaceChanges(previous, current);
        }

        if (!updater._isChanged)
        {
            return nfo;
        }

        return Write(document, xml) + tail;
    }

    private static (string Xml, string Tail) Split(string nfo, string rootName)
    {
        if (!nfo.Contains('<', StringComparison.Ordinal))
        {
            // Only links, which may also follow the XML
            return ($"<{rootName}></{rootName}>", string.IsNullOrWhiteSpace(nfo) ? string.Empty : "\n" + nfo);
        }

        var end = nfo.LastIndexOf("</", StringComparison.Ordinal);
        end = end == -1 ? -1 : nfo.IndexOf('>', end);
        return end == -1 ? (nfo, string.Empty) : (nfo[..(end + 1)], nfo[(end + 1)..]);
    }

    private static string Write(XDocument document, string xml)
    {
        var builder = new StringBuilder();
        var settings = new XmlWriterSettings
        {
            OmitXmlDeclaration = true,
            Indent = false,
            NewLineHandling = NewLineHandling.None,
            CheckCharacters = false
        };
        using (var writer = XmlWriter.Create(builder, settings))
        {
            document.WriteTo(writer);
        }

        // The reader turns all line breaks into \n
        if (xml.Contains("\r\n", StringComparison.Ordinal))
        {
            builder.Replace("\r\n", "\n").Replace("\n", "\r\n");
        }

        var declarationEnd = xml.StartsWith("<?xml", StringComparison.Ordinal) ? xml.IndexOf("?>", StringComparison.Ordinal) : -1;
        return declarationEnd == -1 ? builder.ToString() : xml[..(declarationEnd + 2)] + builder;
    }

    private static string GetIndent(XElement root)
    {
        var first = root.Elements().FirstOrDefault();
        if (first is null)
        {
            return "\n  ";
        }

        if (first.PreviousNode is not XText text)
        {
            return string.Empty;
        }

        var lineBreak = text.Value.LastIndexOf('\n');
        return lineBreak == -1 ? string.Empty : text.Value[lineBreak..];
    }

    private static string GetField(XElement element)
        => _fields.GetValueOrDefault(element.Name.LocalName, element.Name.LocalName);

    /// <summary>
    /// Gets the provider an element holds the id of.
    /// </summary>
    private static string? GetProvider(XElement element)
    {
        var name = element.Name.LocalName;
        switch (name)
        {
            case "id":
                if (element.Value.StartsWith("tt", StringComparison.Ordinal))
                {
                    return "imdb";
                }

                return string.Equals(element.Parent?.Name.LocalName, "tvshow", StringComparison.Ordinal) && element.Value.Length > 0 ? "tvdb" : null;
            case "uniqueid":
                name = element.Attribute("type")?.Value.ToLowerInvariant() ?? string.Empty;
                return name is "tmdbcol" or "tmdbcolid" ? "tmdbcollection" : name;
            case "imdb_id":
                return "imdb";
            case "collectionnumber":
            case "tmdbcolid":
            case "tmdbcol":
                return "tmdbcollection";
            default:
                return name.EndsWith("id", StringComparison.Ordinal) ? name[..^2] : null;
        }
    }

    private static Dictionary<string, XElement> GetIds(XElement content)
    {
        var ids = new Dictionary<string, XElement>(StringComparer.Ordinal);
        foreach (var element in content.Elements())
        {
            if (!string.Equals(element.Name.LocalName, "id", StringComparison.Ordinal) && GetProvider(element) is { } provider)
            {
                ids.TryAdd(provider, element);
            }
        }

        return ids;
    }

    private static ILookup<string, XElement> GetFields(XElement content)
        => content.Elements()
            .Where(i => GetProvider(i) is null && !_untouched.Contains(i.Name.LocalName) && !string.IsNullOrEmpty(i.Value))
            .ToLookup(GetField, StringComparer.Ordinal);

    /// <summary>
    /// Gets what an element says, without what an edit loses or a hand-written file has in addition.
    /// </summary>
    private static string GetKey(XElement element)
    {
        if (!string.Equals(element.Name.LocalName, "actor", StringComparison.Ordinal))
        {
            return element.Name.LocalName + "|" + (element.HasElements ? element.ToString() : element.Value.Trim());
        }

        var type = element.Element("type")?.Value.Trim();
        return string.Join('|', "actor", element.Element("name")?.Value.Trim(), element.Element("role")?.Value.Trim(), string.IsNullOrEmpty(type) ? "Actor" : type);
    }

    private static bool IsCriticRating(XElement rating)
    {
        var name = rating.Attribute("name")?.Value ?? string.Empty;
        return name.Contains("tomato", StringComparison.OrdinalIgnoreCase) && !name.Contains("audience", StringComparison.OrdinalIgnoreCase);
    }

    private void ReplaceTitle(XElement current)
    {
        _isChanged = true;

        var fields = GetFields(current);
        foreach (var field in _titleFields)
        {
            Replace(field, fields[field].ToList(), false);
        }

        var ids = GetIds(current);
        foreach (var element in _root.Elements().ToList())
        {
            var name = element.Name.LocalName;
            var isId = name is "uniqueid" or "id" || _knownIds.Contains(name);
            if (isId && GetProvider(element) is { } provider && !ids.ContainsKey(provider))
            {
                Remove(element);
            }
        }

        // Attributes of <id>
        foreach (var provider in new[] { "imdb", "tmdb", "tvdb" }.Where(i => !ids.ContainsKey(i)))
        {
            SetId(provider, null);
        }

        foreach (var (provider, element) in ids)
        {
            SetId(provider, element);
        }
    }

    private void ReplaceChanges(XElement previous, XElement current)
    {
        var previousFields = GetFields(previous);
        var currentFields = GetFields(current);
        foreach (var field in previousFields.Concat(currentFields).Select(i => i.Key).Distinct(StringComparer.Ordinal).ToList())
        {
            var elements = currentFields[field].ToList();
            if (previousFields[field].Select(GetKey).ToHashSet(StringComparer.Ordinal).SetEquals(elements.Select(GetKey)))
            {
                continue;
            }

            _isChanged = true;
            if (field is "rating" or "criticrating" && _root.Elements("ratings").LastOrDefault() is { } ratings)
            {
                ReplaceRating(field, elements, ratings);
            }
            else
            {
                Replace(field, elements, true);
            }
        }

        var previousIds = GetIds(previous);
        var currentIds = GetIds(current);
        foreach (var provider in previousIds.Keys.Union(currentIds.Keys).ToList())
        {
            var element = currentIds.GetValueOrDefault(provider);
            if (!string.Equals(previousIds.GetValueOrDefault(provider)?.Value, element?.Value, StringComparison.Ordinal))
            {
                _isChanged = true;
                SetId(provider, element);
            }
        }
    }

    private void Replace(string field, List<XElement> elements, bool keepEqual)
    {
        var existing = _root.Elements().Where(i => string.Equals(GetField(i), field, StringComparison.Ordinal)).ToList();

        // Several names mean the same, the file keeps those it already has
        var existingNames = existing.Select(i => i.Name).ToHashSet();
        if (_onlyExisting.Contains(field) || elements.Any(i => existingNames.Contains(i.Name)))
        {
            elements = elements.Where(i => existingNames.Contains(i.Name)).ToList();
        }
        else if (elements.Count > 0)
        {
            elements = elements.Where(i => i.Name == elements[0].Name).ToList();
        }

        XElement? lastKept = null;
        var removed = new List<XElement>();
        foreach (var element in existing)
        {
            var key = GetKey(element);
            var index = keepEqual ? elements.FindIndex(i => string.Equals(GetKey(i), key, StringComparison.Ordinal)) : -1;
            if (index == -1)
            {
                removed.Add(element);
            }
            else
            {
                elements.RemoveAt(index);
                lastKept = element;
            }
        }

        if (lastKept is not null)
        {
            InsertAfter(lastKept, elements);
        }
        else if (removed.Count > 0)
        {
            foreach (var element in elements)
            {
                removed[0].AddBeforeSelf(Format(element, _indent));
                AddIndent(removed[0].AddBeforeSelf);
            }
        }
        else
        {
            Append(elements);
        }

        removed.ForEach(Remove);
    }

    /// <summary>
    /// The parser takes the last value, so a changed rating has to follow the list of ratings.
    /// </summary>
    private void ReplaceRating(string field, List<XElement> elements, XElement ratings)
    {
        foreach (var element in _root.Elements().Where(i => string.Equals(GetField(i), field, StringComparison.Ordinal)).ToList())
        {
            Remove(element);
        }

        if (elements.Count == 0)
        {
            var isCritic = string.Equals(field, "criticrating", StringComparison.Ordinal);
            foreach (var rating in ratings.Elements("rating").Where(i => IsCriticRating(i) == isCritic).ToList())
            {
                Remove(rating);
            }
        }

        InsertAfter(ratings, elements);
    }

    private void SetId(string provider, XElement? element)
    {
        var existing = _root.Elements().Where(i => string.Equals(GetProvider(i), provider, StringComparison.Ordinal)).ToList();
        foreach (var id in existing)
        {
            if (element is null)
            {
                Remove(id);
            }
            else
            {
                id.Value = element.Value;
            }
        }

        var isSet = existing.Count > 0;
        foreach (var attribute in _root.Elements("id").Attributes().Where(i => string.Equals(i.Name.LocalName, provider, StringComparison.OrdinalIgnoreCase)).ToList())
        {
            // Without a value the attribute is removed
            attribute.Parent!.SetAttributeValue(attribute.Name, element?.Value);
            isSet = true;
        }

        if (element is null || isSet)
        {
            return;
        }

        if (_root.Elements().LastOrDefault(i => GetProvider(i) is not null) is { } last)
        {
            InsertAfter(last, [element]);
        }
        else
        {
            Append([element]);
        }
    }

    private void InsertAfter(XElement position, IEnumerable<XElement> elements)
    {
        foreach (var element in elements.Reverse())
        {
            position.AddAfterSelf(Format(element, _indent));
            AddIndent(position.AddAfterSelf);
        }
    }

    private void Append(List<XElement> elements)
    {
        if (elements.Count == 0)
        {
            return;
        }

        if (_root.LastNode is null && _indent.Length > 0)
        {
            _root.Add(new XText("\n"));
        }

        var end = _root.LastNode as XText;
        foreach (var element in elements)
        {
            if (end is null)
            {
                AddIndent(_root.Add);
                _root.Add(Format(element, _indent));
            }
            else
            {
                AddIndent(end.AddBeforeSelf);
                end.AddBeforeSelf(Format(element, _indent));
            }
        }
    }

    private void AddIndent(Action<object> add)
    {
        if (_indent.Length > 0)
        {
            add(new XText(_indent));
        }
    }

    private static void Remove(XElement element)
    {
        if (element.PreviousNode is XText text && string.IsNullOrWhiteSpace(text.Value))
        {
            text.Remove();
        }

        element.Remove();
    }

    private static XElement Format(XElement element, string indent)
    {
        if (!element.HasElements || indent.Length == 0)
        {
            return new XElement(element);
        }

        var result = new XElement(element.Name, element.Attributes());
        var childIndent = indent + indent[1..];
        foreach (var child in element.Elements())
        {
            result.Add(new XText(childIndent));
            result.Add(Format(child, childIndent));
        }

        result.Add(new XText(indent));
        return result;
    }
}
