using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using MediaBrowser.Controller.Collections;

namespace MediaBrowser.XbmcMetadata.Savers;

/// <summary>
/// Changes single entries of an NFO and leaves the rest as it is, including comments and indentation.
/// </summary>
internal sealed partial class NfoUpdater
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
        "title", "sorttitle", "originaltitle", "originallanguage", "plot", "outline", "tagline", "year", "premiered", "enddate",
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

    /// <summary>
    /// The fields whose values from several sources are all kept, so a file that has some may lack others.
    /// </summary>
    private static readonly HashSet<string> _lists = new(StringComparer.Ordinal) { "tag", "studio", "country" };

    /// <summary>
    /// The fields nobody writes by hand, and that may have changed online since.
    /// </summary>
    private static readonly HashSet<string> _onlineFields = new(StringComparer.Ordinal)
    {
        "ratings", "rating", "criticrating", "trailer", "episodeguide", "thumb", "fanart"
    };

    private static readonly HashSet<string> _knownIds = new(StringComparer.OrdinalIgnoreCase)
    {
        "imdbid", "imdb_id", "tmdbid", "tvdbid", "tvrageid", "tvcomid", "zap2itid", "rottentomatoesid",
        "collectionnumber", "tmdbcolid", "tmdbcol", "audiodbartistid", "audiodbalbumid", "musicbrainzartistid",
        "musicbrainzalbumartistid", "musicbrainzalbumid", "musicbrainzreleasegroupid"
    };

    private readonly HashSet<string> _idNames;
    private readonly XElement _root;
    private readonly string _indent;
    private bool _isChanged;

    private NfoUpdater(XElement root, IEnumerable<string>? idKeys)
    {
        // Plugins have ids of their own
        _idNames = new HashSet<string>(_knownIds.Concat((idKeys ?? []).Select(i => i + "id")), StringComparer.OrdinalIgnoreCase);
        _root = root;
        _indent = GetIndent(root);
    }

    /// <summary>
    /// Changes the entries of an NFO.
    /// </summary>
    /// <param name="nfo">The content of the NFO.</param>
    /// <param name="previous">The entries before an edit, or null if the item was identified.</param>
    /// <param name="current">The entries now.</param>
    /// <param name="idKeys">The keys of the providers that may have an id in the NFO, in addition to the usual ones.</param>
    /// <returns>The new content.</returns>
    /// <exception cref="XmlException">The file is not valid XML, for example because it holds several episodes.</exception>
    public static string Update(string nfo, XElement? previous, XElement current, IEnumerable<string>? idKeys = null)
    {
        var (xml, tail) = Split(nfo, current.Name.LocalName);
        var document = Load(xml);
        var updater = new NfoUpdater(document.Root!, idKeys);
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

    /// <summary>
    /// Gets the names of the fields an NFO has without a value.
    /// </summary>
    /// <param name="nfo">The content of the NFO.</param>
    /// <returns>The names.</returns>
    public static IReadOnlyCollection<string> GetEmptyEntries(string nfo)
    {
        try
        {
            return Load(Split(nfo, "nfo").Xml).Root!.Elements()
                .GroupBy(GetField, StringComparer.Ordinal)
                .Where(i => i.All(j => string.IsNullOrWhiteSpace(j.Value)))
                .Select(i => i.Key)
                .ToList();
        }
        catch (XmlException)
        {
            // For example because it holds several episodes
            return [];
        }
    }

    /// <summary>
    /// Gets the entries of an NFO that an edit would contradict. All ids count, even if the NFO does not have them.
    /// </summary>
    /// <param name="nfo">The content of the NFO.</param>
    /// <param name="previous">The entries before the edit.</param>
    /// <param name="current">The entries now.</param>
    /// <returns>The names of the entries.</returns>
    public static IReadOnlyList<string> GetContradictions(string nfo, XElement previous, XElement current)
    {
        HashSet<string> fields;
        try
        {
            fields = GetFields(Load(Split(nfo, current.Name.LocalName).Xml).Root!).Select(i => i.Key).Concat(GetEmptyEntries(nfo)).ToHashSet(StringComparer.Ordinal);
        }
        catch (XmlException)
        {
            // Nobody can read it
            fields = [];
        }

        return GetChangedFields(previous, current)
            .Select(i => i.Field)
            .Where(i => !_onlyExisting.Contains(i) && (fields.Contains(i) || (i is "rating" or "criticrating" && fields.Contains("ratings"))))
            .Concat(GetChangedIds(previous, current).Select(i => i.Provider + "id"))
            .ToList();
    }

    /// <summary>
    /// Removes a wrong match from an NFO.
    /// </summary>
    /// <param name="nfo">The content of the NFO.</param>
    /// <param name="match">The entries of the match, or null if they are not known.</param>
    /// <param name="rootName">The name of the root element.</param>
    /// <param name="idKeys">The keys of the providers that may have an id in the NFO, in addition to the usual ones.</param>
    /// <returns>The new content.</returns>
    /// <exception cref="XmlException">The file is not valid XML, for example because it holds several episodes.</exception>
    public static string RemoveMatch(string nfo, XElement? match, string rootName, IEnumerable<string>? idKeys = null)
    {
        var (xml, tail) = Split(nfo, rootName);
        var document = Load(xml);
        var updater = new NfoUpdater(document.Root!, idKeys);
        updater.RemoveMatch(match);

        // The parser reads the ids of links after the XML
        return Write(document, xml) + (tail.Contains("://", StringComparison.Ordinal) ? string.Empty : tail);
    }

    /// <summary>
    /// Adds the ids and the other entries that describe the title an NFO does not have yet. Those it has stay as they are.
    /// </summary>
    /// <param name="nfo">The content of the NFO.</param>
    /// <param name="current">The entries now.</param>
    /// <returns>The new content.</returns>
    /// <exception cref="XmlException">The file is not valid XML, for example because it holds several episodes.</exception>
    public static string AddMissing(string nfo, XElement current)
    {
        var (xml, tail) = Split(nfo, current.Name.LocalName);
        var document = Load(xml);
        var updater = new NfoUpdater(document.Root!, null);
        updater.AddMissingFields(current);
        updater.AddMissingIds(current);

        return updater._isChanged ? Write(document, xml) + tail : nfo;
    }

    /// <summary>
    /// Adds a collection to an NFO that does not name it yet.
    /// </summary>
    /// <param name="nfo">The content of the NFO.</param>
    /// <param name="rootName">The name of the root element.</param>
    /// <param name="set">The collection.</param>
    /// <param name="onlineSets">The collections that no longer count once the NFO names one, so they are added with the first.</param>
    /// <returns>The new content.</returns>
    /// <exception cref="XmlException">The file is not valid XML, for example because it holds several episodes.</exception>
    public static string AddSet(string nfo, string rootName, XElement set, IEnumerable<XElement> onlineSets)
    {
        var (xml, tail) = Split(nfo, rootName);
        var document = Load(xml);
        var updater = new NfoUpdater(document.Root!, null);

        var name = GetSetNames(set).Single();
        var existing = updater._root.Elements("set").Where(i => GetSetNames(i).Any(j => j.Length > 0)).ToList();
        if (existing.SelectMany(GetSetNames).Contains(name, StringComparer.OrdinalIgnoreCase))
        {
            return nfo;
        }

        if (existing.Count > 0)
        {
            updater.InsertAfter(existing[^1], [set]);
        }
        else
        {
            updater.Append([.. onlineSets.Where(i => !GetSetNames(i).Contains(name, StringComparer.OrdinalIgnoreCase)), set]);
        }

        return Write(document, xml) + tail;
    }

    /// <summary>
    /// Replaces the collection of a former match. Entries that name the same collection are made one.
    /// </summary>
    /// <param name="nfo">The content of the NFO.</param>
    /// <param name="rootName">The name of the root element.</param>
    /// <param name="former">The collection to remove, or null.</param>
    /// <param name="current">The entry to add if the NFO does not name the collection yet, or null.</param>
    /// <returns>The new content.</returns>
    /// <exception cref="XmlException">The file is not valid XML, for example because it holds several episodes.</exception>
    public static string ReplaceSet(string nfo, string rootName, OnlineCollection? former, XElement? current)
    {
        var (xml, tail) = Split(nfo, rootName);
        var document = Load(xml);
        var updater = new NfoUpdater(document.Root!, null);

        // Most have one name, those with several are left alone
        var sets = updater._root.Elements("set").Where(i => GetSetNames(i).Count(j => j.Length > 0) == 1).ToList();
        var removed = former is null ? [] : sets.Where(i => former.IsSame(GetSetName(i), GetTmdbId(i))).ToList();
        foreach (var group in sets.Except(removed).GroupBy(GetSetName, StringComparer.OrdinalIgnoreCase).ToList())
        {
            // The one with the id says more
            var kept = group.FirstOrDefault(i => GetTmdbId(i) is not null) ?? group.First();
            removed.AddRange(group.Where(i => i != kept && (GetTmdbId(i) is null || GetTmdbId(i) == GetTmdbId(kept))));
        }

        var isAdded = current is not null
            && !updater._root.Elements("set")
                .Except(removed)
                .Any(i => GetSetNames(i).Contains(GetSetName(current), StringComparer.OrdinalIgnoreCase)
                    || (GetTmdbId(current) is { } id && string.Equals(GetTmdbId(i), id, StringComparison.Ordinal)));
        if (!isAdded && removed.Count == 0)
        {
            return nfo;
        }

        if (isAdded)
        {
            if (updater._root.Elements("set").LastOrDefault(i => GetSetNames(i).Any(j => j.Length > 0)) is { } last)
            {
                updater.InsertAfter(last, [current!]);
            }
            else
            {
                updater.Append([current!]);
            }
        }

        removed.ForEach(i => Remove(i));

        return Write(document, xml) + tail;
    }

    private static string GetSetName(XElement set)
        => GetSetNames(set).First(i => i.Length > 0);

    private static string? GetTmdbId(XElement set)
        => set.Attribute("tmdbcolid")?.Value.Trim() is { Length: > 0 } id ? id : null;

    private static IEnumerable<string> GetSetNames(XElement set)
        => (set.HasElements ? set.Elements("name") : [set]).Select(i => i.Value.Trim());

    [GeneratedRegex(@"<\?nfo-source ([0-9]+)\?>")]
    private static partial Regex SourceRegex();

    private static XDocument Load(string xml)
    {
        using var reader = XmlReader.Create(new StringReader(xml), new XmlReaderSettings { CheckCharacters = false });
        var document = XDocument.Load(reader, LoadOptions.PreserveWhitespace);
        foreach (var (element, text) in document.Root!.Elements().Zip(GetSources(xml)))
        {
            element.AddAnnotation(new Source(text, element.ToString(SaveOptions.DisableFormatting)));
        }

        return document;
    }

    /// <summary>
    /// Gets the entries exactly as they are in the file. Written anew they would lose the form of quotes, entities and empty elements.
    /// </summary>
    private static List<string> GetSources(string xml)
    {
        var lines = new List<int> { 0 };
        for (var i = 0; i < xml.Length; i++)
        {
            if (xml[i] == '\n' || (xml[i] == '\r' && (i + 1 == xml.Length || xml[i + 1] != '\n')))
            {
                lines.Add(i + 1);
            }
        }

        var sources = new List<string>();
        var start = -1;
        using var reader = XmlReader.Create(new StringReader(xml), new XmlReaderSettings { CheckCharacters = false });
        while (reader.Read())
        {
            var isEnd = reader.NodeType == XmlNodeType.EndElement;
            if (reader.Depth != (isEnd ? 0 : 1))
            {
                continue;
            }

            // The position is that of the name or text, without what introduces it
            var info = (IXmlLineInfo)reader;
            var introduction = reader.NodeType switch
            {
                XmlNodeType.Element => 1,
                XmlNodeType.EndElement or XmlNodeType.ProcessingInstruction => 2,
                XmlNodeType.Comment => 4,
                XmlNodeType.CDATA => 9,
                _ => 0
            };
            var position = lines[info.LineNumber - 1] + info.LinePosition - 1 - introduction;
            if (start != -1)
            {
                sources.Add(xml[start..position]);
            }

            start = reader.NodeType == XmlNodeType.Element ? position : -1;
        }

        return sources;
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
        var sources = new List<string>();
        foreach (var element in document.Root!.Elements().ToList())
        {
            if (element.Annotation<Source>() is { } source && string.Equals(source.Content, element.ToString(SaveOptions.DisableFormatting), StringComparison.Ordinal))
            {
                element.ReplaceWith(new XProcessingInstruction("nfo-source", sources.Count.ToString(CultureInfo.InvariantCulture)));
                sources.Add(source.Text);
            }
        }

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
        var result = SourceRegex().Replace(builder.ToString(), i => sources[int.Parse(i.Groups[1].ValueSpan, CultureInfo.InvariantCulture)]);
        return declarationEnd == -1 ? result : xml[..(declarationEnd + 2)] + result;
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
                return name.EndsWith("id", StringComparison.OrdinalIgnoreCase) ? name[..^2].ToLowerInvariant() : null;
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

    private void RemoveMatch(XElement? match)
    {
        // The writer has several names for one thing, the file may have any
        var entries = (match?.Elements() ?? [])
            .Where(i => !string.IsNullOrWhiteSpace(i.Value))
            .Select(i => GetField(i) + GetText(i))
            .ToHashSet(StringComparer.Ordinal);

        var isPlotRemoved = false;
        foreach (var element in _root.Elements().ToList())
        {
            var name = element.Name.LocalName;
            var field = GetField(element);
            var isId = name is "uniqueid" || _idNames.Contains(name) || (name is "id" && GetProvider(element) is not null);
            if (isId || _onlineFields.Contains(field) || (_titleFields.Contains(field) && field is not ("title" or "sorttitle" or "originaltitle") && entries.Contains(field + GetText(element))))
            {
                isPlotRemoved |= string.Equals(field, "plot", StringComparison.Ordinal);
                Remove(element);
            }
        }

        if (isPlotRemoved)
        {
            Replace("outline", [], false);
        }

        foreach (var provider in new[] { "imdb", "tmdb", "tvdb" })
        {
            SetId(provider, null);
        }
    }

    private static string GetText(XElement element)
    {
        var key = GetKey(element);
        return key[key.IndexOf('|', StringComparison.Ordinal)..];
    }

    private void AddMissingFields(XElement current)
    {
        var fields = GetFields(current);
        foreach (var field in _titleFields.Where(i => !_onlyExisting.Contains(i) && fields.Contains(i)))
        {
            var elements = fields[field].ToList();
            var existing = _root.Elements().Where(i => string.Equals(GetField(i), field, StringComparison.Ordinal) && !string.IsNullOrWhiteSpace(i.Value)).ToList();
            if (existing.Count == 0)
            {
                // The list may have it as well
                if (field is not ("rating" or "criticrating") || !_root.Elements("ratings").Elements("rating").Any(i => IsCriticRating(i) == (field == "criticrating")))
                {
                    _isChanged = true;
                    Replace(field, elements, true);
                }
            }
            else if (_lists.Contains(field))
            {
                // One entry may name several, separated by slashes
                var values = existing.SelectMany(i => i.Value.Split('/').Append(i.Value)).Select(i => i.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
                var missing = elements.Where(i => values.Add(i.Value.Trim())).ToList();
                _isChanged |= missing.Count > 0;
                InsertAfter(existing[^1], missing);
            }
        }
    }

    private void AddMissingIds(XElement current)
    {
        var existing = _root.Elements()
            .Where(i => !string.IsNullOrWhiteSpace(i.Value))
            .Select(GetProvider)
            .Concat(_root.Elements("id").Attributes().Select(i => i.Name.LocalName))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // That of the collection is up to the NFO
        foreach (var (provider, element) in GetIds(current))
        {
            if (!existing.Contains(provider) && !string.Equals(provider, "tmdbcollection", StringComparison.Ordinal) && !string.IsNullOrWhiteSpace(element.Value))
            {
                _isChanged = true;
                SetId(provider, element);
            }
        }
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
            var isId = name is "uniqueid" or "id" || _idNames.Contains(name);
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
        foreach (var (field, elements) in GetChangedFields(previous, current))
        {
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

        foreach (var (provider, element) in GetChangedIds(previous, current))
        {
            _isChanged = true;
            SetId(provider, element);
        }
    }

    private static List<(string Field, List<XElement> Elements)> GetChangedFields(XElement previous, XElement current)
    {
        var previousFields = GetFields(previous);
        var currentFields = GetFields(current);
        return previousFields.Concat(currentFields)
            .Select(i => i.Key)
            .Distinct(StringComparer.Ordinal)
            .Where(i => !previousFields[i].Select(GetKey).ToHashSet(StringComparer.Ordinal).SetEquals(currentFields[i].Select(GetKey)))
            .Select(i => (i, currentFields[i].ToList()))
            .ToList();
    }

    private static List<(string Provider, XElement? Element)> GetChangedIds(XElement previous, XElement current)
    {
        var previousIds = GetIds(previous);
        var currentIds = GetIds(current);
        return previousIds.Keys.Union(currentIds.Keys)
            .Select(i => (Provider: i, Element: currentIds.GetValueOrDefault(i)))
            .Where(i => !string.Equals(previousIds.GetValueOrDefault(i.Provider)?.Value, i.Element?.Value, StringComparison.Ordinal))
            .ToList();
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

        if (removed.Any(i => i.Nodes().OfType<XCData>().Any()))
        {
            elements = elements.Select(i => i.HasElements ? i : new XElement(i.Name, i.Attributes(), new XCData(i.Value))).ToList();
        }

        // A comment stays with an entry whose value changes
        var isReplaced = lastKept is null && elements.Count > 0;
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

        foreach (var element in removed)
        {
            Remove(element, isReplaced && element == removed[0]);
        }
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
        var last = GetComments(position).LastOrDefault() ?? position;
        foreach (var element in elements.Reverse())
        {
            last.AddAfterSelf(Format(element, _indent));
            AddIndent(last.AddAfterSelf);
        }
    }

    private void Append(List<XElement> elements)
    {
        if (elements.Count == 0)
        {
            return;
        }

        // The own rating stays the last entry
        if (_root.Elements().LastOrDefault() is { } last && string.Equals(last.Name.LocalName, "userrating", StringComparison.Ordinal))
        {
            foreach (var element in elements)
            {
                last.AddBeforeSelf(Format(element, _indent));
                AddIndent(last.AddBeforeSelf);
            }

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

    /// <summary>
    /// Gets the comments that follow an entry in the same line and therefore belong to it.
    /// </summary>
    private static List<XNode> GetComments(XElement element)
    {
        var comments = new List<XNode>();
        for (var node = element.NextNode; node is XComment || (node is XText text && string.IsNullOrWhiteSpace(text.Value) && !text.Value.Contains('\n', StringComparison.Ordinal)); node = node.NextNode)
        {
            comments.Add(node);
        }

        // Without the space that follows them
        return comments.Take(comments.FindLastIndex(i => i is XComment) + 1).ToList();
    }

    private static void Remove(XElement element, bool keepComments = false)
    {
        if (!keepComments)
        {
            GetComments(element).ForEach(i => i.Remove());
        }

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

    /// <summary>
    /// An entry as it is in the file.
    /// </summary>
    /// <param name="Text">The text in the file.</param>
    /// <param name="Content">What it says, to notice changes.</param>
    private sealed record Source(string Text, string Content);
}
