#:package Microsoft.CodeAnalysis.CSharp@4.14.0
#:property ManagePackageVersionsCentrally=false
#:property TargetFramework=net10.0
#:property TreatWarningsAsErrors=false
// A file-based app is set up for native AOT by default, which brings the ILCompiler package in: this one runs with dotnet run only.
#:property PublishAot=false

// Fills the XML doc comments of Avonic's Ionic members from Ionic's own docs (node_modules/@ionic/docs/core.json), word for
// word, as the packages' IntelliSense: a prop's text on its CLR property, an event's on its CLR event, a method's on its method,
// a slot's on its content property. Then the forms .NET and Avalonia use, for the members they fit: <inheritdoc/> on an
// override, "Defines the X property" on an Avalonia property's field, and so on. Only members with no doc comment are written; a member that has one is left alone, so the
// text can be edited where Avonic differs, and a run after a new control fills only its members.
//
//   dotnet run tools/xmldocs/fill.cs            writes the comments
//   dotnet run tools/xmldocs/fill.cs --check    writes nothing; lists the Ionic members with no comment, exit 1 if any
//
// See tools/xmldocs/README.md.

using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

var check = args.Contains("--check");
var root = FindRoot();
string[] sources = [Path.Combine(root, "src", "Avonic.Components"), Path.Combine(root, "src", "Avonic.Themes")];
var coreJson = Path.Combine(root, "node_modules", "@ionic", "docs", "core.json");
if (!File.Exists(coreJson))
{
    Console.Error.WriteLine($"No {coreJson}: run npm install first.");
    return 2;
}

var files = sources.SelectMany(source => Directory.EnumerateFiles(source, "*.cs", SearchOption.AllDirectories))
    .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
             && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
    .Order(StringComparer.Ordinal)
    .ToList();
var trees = files.ToDictionary(f => f, f => CSharpSyntaxTree.ParseText(File.ReadAllText(f), path: f));

// Every type's members, across partial files, and every enum's members.
var types = new Dictionary<string, List<MemberDeclarationSyntax>>(StringComparer.Ordinal);
var enums = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
foreach (var tree in trees.Values)
{
    foreach (var type in tree.GetRoot().DescendantNodes().OfType<TypeDeclarationSyntax>())
    {
        if (!types.TryGetValue(type.Identifier.Text, out var list))
        {
            types[type.Identifier.Text] = list = [];
        }

        list.AddRange(type.Members);
    }

    foreach (var e in tree.GetRoot().DescendantNodes().OfType<EnumDeclarationSyntax>())
    {
        enums[e.Identifier.Text] = e.Members.Select(m => m.Identifier.Text).ToHashSet(StringComparer.Ordinal);
    }
}

var edits = new Dictionary<SyntaxTree, List<(int Position, string Text)>>();
var enumValues = new Dictionary<(string Enum, string Member), string>();
var added = new HashSet<MemberDeclarationSyntax>();
var missing = new List<string>();
var unmapped = new List<string>();

using var doc = JsonDocument.Parse(File.ReadAllText(coreJson));
foreach (var component in doc.RootElement.GetProperty("components").EnumerateArray())
{
    var tag = component.GetProperty("tag").GetString()!;
    var typeName = "Avonic" + Pascal(tag["ion-".Length..]);
    if (!types.TryGetValue(typeName, out var members))
    {
        unmapped.Add($"{tag}: no {typeName}");
        continue;
    }

    var shortName = typeName["Avonic".Length..];
    var context = new Context(typeName, shortName, members, types, enums);

    // Ionic's names for this component, so a name in backticks becomes a cref to Avonic's member.
    foreach (var prop in component.GetProperty("props").EnumerateArray())
    {
        if (context.Property(prop.GetProperty("name").GetString()!) is { } p)
        {
            context.Names[prop.GetProperty("name").GetString()!] = p.Identifier.Text;
        }
    }

    foreach (var ev in component.GetProperty("events").EnumerateArray())
    {
        var name = Pascal(ev.GetProperty("event").GetString()!);
        if (context.Event(name) is not null)
        {
            context.Names[ev.GetProperty("event").GetString()!] = name;
        }
    }

    foreach (var method in component.GetProperty("methods").EnumerateArray())
    {
        var name = Pascal(method.GetProperty("name").GetString()!);
        if (context.Methods(name).Any())
        {
            context.Names[method.GetProperty("name").GetString()!] = name;
        }
    }

    foreach (var prop in component.GetProperty("props").EnumerateArray())
    {
        var name = prop.GetProperty("name").GetString()!;
        var text = prop.GetProperty("docs").GetString() ?? "";
        if (context.Property(name) is not { } property || text.Length == 0)
        {
            continue;
        }

        var enumType = property.Type is IdentifierNameSyntax id && enums.ContainsKey(id.Identifier.Text) ? id.Identifier.Text
            : property.Type is NullableTypeSyntax { ElementType: IdentifierNameSyntax nid } && enums.ContainsKey(nid.Identifier.Text) ? nid.Identifier.Text
            : null;
        if (enumType is not null && prop.TryGetProperty("values", out var values))
        {
            foreach (var value in values.EnumerateArray())
            {
                if (value.TryGetProperty("value", out var v) && v.ValueKind == JsonValueKind.String
                    && enums[enumType].Contains(Pascal(v.GetString()!)))
                {
                    enumValues.TryAdd((enumType, Pascal(v.GetString()!)), v.GetString()!);
                }
            }
        }

        var remarks = FieldRemarks(context.Field(property.Identifier.Text + "Property"), name);
        Add(property, $"{tag} {name}", Summary(Markdown(text, context, enumType)) + remarks);
    }

    foreach (var ev in component.GetProperty("events").EnumerateArray())
    {
        var name = ev.GetProperty("event").GetString()!;
        var text = ev.GetProperty("docs").GetString() ?? "";
        if (context.Event(Pascal(name)) is not { } member || text.Length == 0)
        {
            continue;
        }

        Add(member, $"{tag} {name}", Summary(Markdown(text, context, null)));
    }

    foreach (var method in component.GetProperty("methods").EnumerateArray())
    {
        var name = method.GetProperty("name").GetString()!;
        var text = method.GetProperty("docs").GetString() ?? "";
        if (text.Length == 0)
        {
            continue;
        }

        var parameters = method.GetProperty("parameters").EnumerateArray()
            .ToDictionary(p => p.GetProperty("name").GetString()!, p => p.GetProperty("docs").GetString() ?? "");
        foreach (var overload in context.Methods(Pascal(name)))
        {
            var comment = new StringBuilder(Summary(Markdown(text, context, null)));
            foreach (var parameter in overload.ParameterList.Parameters)
            {
                if (parameters.TryGetValue(parameter.Identifier.Text, out var p) && p.Length > 0)
                {
                    comment.Append($"<param name=\"{parameter.Identifier.Text}\">{Markdown(p, context, null)}</param>\n");
                }
            }

            Add(overload, $"{tag} {name}()", comment.ToString());
        }
    }

    foreach (var slot in component.GetProperty("slots").EnumerateArray())
    {
        var name = slot.GetProperty("name").GetString()!;
        var text = slot.GetProperty("docs").GetString() ?? "";
        if (text.Length == 0)
        {
            continue;
        }

        var candidates = name.Length == 0 ? new[] { "Content", "Items" } : [Pascal(name) + "Content"];
        foreach (var candidate in candidates)
        {
            if (context.OwnProperty(candidate) is { } member)
            {
                Add(member, $"{tag} slot {(name.Length == 0 ? "(default)" : name)}", Summary(Markdown(text, context, null)));
            }
        }
    }
}

// Then the forms .NET and Avalonia use, for any public member left: an override inherits its base's comment; an Avalonia
// property's or routed event's field, an attached property's accessors and a constructor say what they are; an enum's member
// names the Ionic value it stands for.
foreach (var tree in trees.Values)
{
    foreach (var type in tree.GetRoot().DescendantNodes().OfType<BaseTypeDeclarationSyntax>().Where(IsVisibleType))
    {
        if (type is EnumDeclarationSyntax e)
        {
            foreach (var member in e.Members)
            {
                if (enumValues.TryGetValue((e.Identifier.Text, member.Identifier.Text), out var value))
                {
                    Add(member, $"{e.Identifier.Text}.{member.Identifier.Text}", $"<summary>Ionic's <c>\"{Escape(value)}\"</c>.</summary>\n");
                }
            }

            continue;
        }

        var members = ((TypeDeclarationSyntax)type).Members;
        var name = type.Identifier.Text;
        foreach (var member in members.Where(m => IsVisibleMember(m, type)))
        {
            switch (member)
            {
                case MethodDeclarationSyntax or PropertyDeclarationSyntax or EventDeclarationSyntax when member.Modifiers.Any(SyntaxKind.OverrideKeyword):
                    Add(member, $"{name} override", "<inheritdoc/>\n");
                    break;
                case ConstructorDeclarationSyntax ctor when !ctor.Modifiers.Any(SyntaxKind.StaticKeyword):
                    Add(member, $"{name} constructor",
                        $"<summary>Initializes a new instance of the <see cref=\"{Cref(type)}\"/> {(type is StructDeclarationSyntax ? "struct" : "class")}.</summary>\n");
                    break;
                case FieldDeclarationSyntax field when field.Modifiers.Any(SyntaxKind.StaticKeyword) && field.Declaration.Variables.Count == 1:
                {
                    var fieldName = field.Declaration.Variables[0].Identifier.Text;
                    var typeText = field.Declaration.Type.ToString();
                    if (fieldName.EndsWith("Property") && typeText.Contains("Property"))
                    {
                        var clr = fieldName[..^"Property".Length];
                        if (HasMember(members, clr))
                        {
                            Add(member, $"{name}.{fieldName}", $"<summary>Defines the <see cref=\"{clr}\"/> property.</summary>\n");
                        }
                        else if (HasMember(members, "Get" + clr))
                        {
                            Add(member, $"{name}.{fieldName}", $"<summary>Defines the {clr} attached property, read with <see cref=\"Get{clr}\"/>.</summary>\n");
                        }
                    }
                    else if (fieldName.EndsWith("Event") && typeText.Contains("RoutedEvent"))
                    {
                        var clr = fieldName[..^"Event".Length];
                        Add(member, $"{name}.{fieldName}", HasMember(members, clr)
                            ? $"<summary>Defines the <see cref=\"{clr}\"/> event.</summary>\n"
                            : $"<summary>Defines the {clr} routed event.</summary>\n");
                    }

                    break;
                }
                case MethodDeclarationSyntax method when method.Modifiers.Any(SyntaxKind.StaticKeyword)
                                                         && Regex.Match(method.Identifier.Text, "^(?<verb>Get|Set)(?<name>[A-Z].*)$") is { Success: true } accessor
                                                         && Field(members, accessor.Groups["name"].Value + "Property") is not null:
                {
                    var property = accessor.Groups["name"].Value + "Property";
                    var parameters = method.ParameterList.Parameters;
                    var comment = new StringBuilder(accessor.Groups["verb"].Value == "Get"
                        ? $"<summary>Gets the value of the <see cref=\"{property}\"/> attached property on an element.</summary>\n"
                        : $"<summary>Sets the value of the <see cref=\"{property}\"/> attached property on an element.</summary>\n");
                    if (parameters.Count > 0)
                    {
                        comment.Append($"<param name=\"{parameters[0].Identifier.Text}\">The element.</param>\n");
                    }

                    if (parameters.Count > 1)
                    {
                        comment.Append($"<param name=\"{parameters[1].Identifier.Text}\">The value.</param>\n");
                    }

                    if (accessor.Groups["verb"].Value == "Get")
                    {
                        comment.Append("<returns>The value.</returns>\n");
                    }

                    Add(member, $"{name}.{method.Identifier.Text}", comment.ToString());
                    break;
                }
            }
        }
    }
}

if (check)
{
    foreach (var line in missing)
    {
        Console.WriteLine($"no doc comment: {line}");
    }

    return missing.Count == 0 ? 0 : 1;
}

var written = 0;
foreach (var (tree, list) in edits)
{
    var text = tree.GetText();
    var changes = list.GroupBy(e => e.Position).Select(g => new TextChange(new TextSpan(g.Key, 0), g.First().Text));
    var updated = text.WithChanges(changes).ToString();
    File.WriteAllText(tree.FilePath, updated, new UTF8Encoding(HasBom(tree.FilePath)));
    written += list.Count;
}

Console.WriteLine($"{written} doc comments written in {edits.Count} files.");
foreach (var line in unmapped)
{
    Console.WriteLine(line);
}

return 0;

void Add(MemberDeclarationSyntax member, string what, string comment)
{
    if (HasDocComment(member) || !added.Add(member))
    {
        return;
    }

    missing.Add($"{what} ({Path.GetRelativePath(root, member.SyntaxTree.FilePath)})");
    var (position, indent) = InsertionPoint(member);
    var lines = comment.TrimEnd('\n').Split('\n').Select(l => $"{indent}/// {l}".TrimEnd());
    var block = string.Join(Newline(member.SyntaxTree), lines) + Newline(member.SyntaxTree);
    if (!edits.TryGetValue(member.SyntaxTree, out var list))
    {
        edits[member.SyntaxTree] = list = [];
    }

    list.Add((position, block));
}

static bool IsVisibleType(BaseTypeDeclarationSyntax type)
{
    for (SyntaxNode? node = type; node is BaseTypeDeclarationSyntax t; node = node.Parent)
    {
        if (!t.Modifiers.Any(SyntaxKind.PublicKeyword)
            && !(t.Modifiers.Any(SyntaxKind.ProtectedKeyword) && !t.Modifiers.Any(SyntaxKind.PrivateKeyword)))
        {
            return false;
        }
    }

    return true;
}

static bool IsVisibleMember(MemberDeclarationSyntax member, BaseTypeDeclarationSyntax type) =>
    member.Modifiers.Any(SyntaxKind.PublicKeyword)
    || (member.Modifiers.Any(SyntaxKind.ProtectedKeyword) && !member.Modifiers.Any(SyntaxKind.PrivateKeyword)
        && !type.Modifiers.Any(SyntaxKind.SealedKeyword) && type is not StructDeclarationSyntax);

static bool HasMember(SyntaxList<MemberDeclarationSyntax> members, string name) => members.Any(m => m switch
{
    PropertyDeclarationSyntax p => p.Identifier.Text == name,
    EventDeclarationSyntax e => e.Identifier.Text == name,
    EventFieldDeclarationSyntax e => e.Declaration.Variables.Any(v => v.Identifier.Text == name),
    MethodDeclarationSyntax method => method.Identifier.Text == name,
    _ => false,
});

static FieldDeclarationSyntax? Field(SyntaxList<MemberDeclarationSyntax> members, string name) =>
    members.OfType<FieldDeclarationSyntax>().FirstOrDefault(f => f.Declaration.Variables.Any(v => v.Identifier.Text == name));

// A cref to a type, its type parameters in braces.
static string Cref(BaseTypeDeclarationSyntax type) => type is TypeDeclarationSyntax { TypeParameterList: { } list }
    ? $"{type.Identifier.Text}{{{string.Join(",", list.Parameters.Select(p => p.Identifier.Text))}}}"
    : type.Identifier.Text;

static bool HasDocComment(MemberDeclarationSyntax member) =>
    member.GetLeadingTrivia().Any(t => t.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia)
                                     || t.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia));

// Before the comment lines right above the member (none if a blank line separates them, as a section's heading), or its
// first line (its attributes), at its indentation.
static (int Position, string Indent) InsertionPoint(MemberDeclarationSyntax member)
{
    var text = member.SyntaxTree.GetText();
    var line = text.Lines.GetLineFromPosition(member.SpanStart);
    var indent = line.ToString()[..(member.SpanStart - line.Start)];
    var number = line.LineNumber;
    while (number > 0 && text.Lines[number - 1].ToString().TrimStart() is var above
           && (above.StartsWith("//") || above.StartsWith("/*") || above.StartsWith("*")))
    {
        number--;
    }

    return (text.Lines[number].Start, indent);
}

static string Newline(SyntaxTree tree) => tree.GetText().ToString().Contains("\r\n") ? "\r\n" : "\n";

static bool HasBom(string path)
{
    var bytes = File.ReadAllBytes(path);
    return bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF;
}

static string Summary(string body) => body.Contains('\n') || body.Length > 100
    ? $"<summary>\n{body}\n</summary>\n"
    : $"<summary>{body}</summary>\n";

// What the field's comment says beyond "Ionic <c>name</c>", as remarks on the CLR property: where Avonic differs, or how.
static string FieldRemarks(FieldDeclarationSyntax? field, string ionicName)
{
    if (field is null)
    {
        return "";
    }

    var docTrivia = field.GetLeadingTrivia().FirstOrDefault(t => t.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia));
    if (docTrivia == default)
    {
        return "";
    }

    var raw = string.Join(" ", docTrivia.ToFullString().Split('\n').Select(l => l.Trim().TrimStart('/').Trim()))
        .Trim();
    var match = Regex.Match(raw, @"^<summary>\s*(?<body>.*?)\s*</summary>(?<rest>.*)$", RegexOptions.Singleline);
    if (!match.Success)
    {
        return "";
    }

    var body = match.Groups["body"].Value;
    // "Ionic <c>name</c>. More" keeps the rest; "Ionic <c>name</c>: what it is. More" only what follows its first sentence,
    // as the first restates Ionic's.
    var prefix = Regex.Match(body, $@"^Ionic <c>{Regex.Escape(ionicName)}</c>(?<sep>[.:,]?)\s*", RegexOptions.IgnoreCase);
    if (prefix.Success)
    {
        body = body[prefix.Length..];
        if (prefix.Groups["sep"].Value is ":" or ",")
        {
            var end = Regex.Match(body, @"\.\s+(?=[A-Z<])");
            body = end.Success ? body[(end.Index + end.Length)..] : "";
        }
    }

    body = body.Trim();
    if (body.Length == 0)
    {
        return "";
    }

    body = char.ToUpperInvariant(body[0]) + body[1..];
    if (!body.EndsWith('.') && !body.EndsWith(')'))
    {
        body += ".";
    }

    return $"<remarks>\n{Wrap(body)}\n</remarks>\n";
}

// Ionic's Markdown as XML doc: `code` as a cref to Avonic's member when it names one, <c> otherwise; true, false, null and
// undefined as langwords; a quoted value of an enum prop as its member; links as hrefs; paragraphs and lists.
static string Markdown(string text, Context context, string? enumType)
{
    var paragraphs = new List<string>();
    var list = new List<string>();
    foreach (var block in Regex.Split(text.Replace("\r\n", "\n").Trim(), @"\n\s*\n"))
    {
        var lines = block.Split('\n');
        var prose = new List<string>();
        foreach (var line in lines)
        {
            var item = Regex.Match(line, @"^\s*[-*]\s+(.*)$");
            if (item.Success)
            {
                list.Add(Inline(item.Groups[1].Value, context, enumType));
            }
            else if (list.Count > 0 && line.StartsWith("  "))
            {
                list[^1] += " " + Inline(line.Trim(), context, enumType);
            }
            else
            {
                Flush();
                prose.Add(Inline(line.Trim(), context, enumType));
            }
        }

        if (prose.Count > 0)
        {
            paragraphs.Add(Wrap(string.Join(" ", prose)));
        }

        Flush();
    }

    return paragraphs.Count == 1 ? paragraphs[0] : string.Join("\n", paragraphs.Select(p => p.StartsWith("<list") ? p : $"<para>\n{p}\n</para>"));

    void Flush()
    {
        if (list.Count == 0)
        {
            return;
        }

        paragraphs.Add("<list type=\"bullet\">\n" + string.Join("\n", list.Select(i => $"<item><description>{i}</description></item>")) + "\n</list>");
        list.Clear();
    }
}

static string Inline(string text, Context context, string? enumType)
{
    var output = new StringBuilder();
    var pattern = new Regex(@"`(?<code>[^`]+)`|\[(?<label>[^\]]+)\]\((?<url>[^)]+)\)");
    var last = 0;
    foreach (Match m in pattern.Matches(text))
    {
        output.Append(Escape(text[last..m.Index]));
        // `label` slot: the slot's content property, not the prop of the same name.
        var slot = m.Groups["code"].Success && Regex.IsMatch(text[(m.Index + m.Length)..], @"^\s+slot\b")
            ? context.OwnProperty(Pascal(m.Groups["code"].Value) + "Content") : null;
        output.Append(slot is not null ? $"<see cref=\"{slot.Identifier.Text}\"/>"
            : m.Groups["code"].Success ? Code(m.Groups["code"].Value, context, enumType) : Link(m.Groups["label"].Value, m.Groups["url"].Value));
        last = m.Index + m.Length;
    }

    output.Append(Escape(text[last..]));
    var result = output.ToString();
    if (enumType is not null)
    {
        // A value in plain quotes ("round"), outside a tag, as its member.
        result = Regex.Replace(result, @"(?<![=\w])""(?<v>[a-z][a-z-]*)""(?![^<]*>)",
            m => context.Enums[enumType].Contains(Pascal(m.Groups["v"].Value)) ? $"<see cref=\"{enumType}.{Pascal(m.Groups["v"].Value)}\"/>" : m.Value);
    }

    return result;
}

static string Link(string label, string url)
{
    if (url.StartsWith('/'))
    {
        url = "https://ionicframework.com" + (url.StartsWith("/docs") ? "" : "/docs") + url;
    }

    return $"<see href=\"{Escape(url)}\">{Escape(label)}</see>";
}

static string Code(string code, Context context, string? enumType)
{
    switch (code)
    {
        case "true" or "false" or "null":
            return $"<see langword=\"{code}\"/>";
        case "undefined":
            return "<see langword=\"null\"/>";
    }

    var quoted = Regex.Match(code, @"^[""'](?<v>[^""']*)[""']$");
    if (quoted.Success && enumType is not null && context.Enums[enumType].Contains(Pascal(quoted.Groups["v"].Value)))
    {
        return $"<see cref=\"{enumType}.{Pascal(quoted.Groups["v"].Value)}\"/>";
    }

    if (context.Names.TryGetValue(code, out var member))
    {
        return $"<see cref=\"{member}\"/>";
    }

    var tag = Regex.Match(code, @"^<?(?<tag>ion-[a-z-]+)>?$");
    if (tag.Success && context.Types.ContainsKey("Avonic" + Pascal(tag.Groups["tag"].Value["ion-".Length..])))
    {
        return $"<see cref=\"Avonic{Pascal(tag.Groups["tag"].Value["ion-".Length..])}\"/>";
    }

    return $"<c>{Escape(code)}</c>";
}

static string Escape(string text) => text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

// Lines of up to 120 characters; a tag is never split.
static string Wrap(string text)
{
    var lines = new List<string>();
    var line = new StringBuilder();
    foreach (var word in Regex.Split(text, @"(?<=\S)\s+(?=\S)(?![^<]*>)"))
    {
        if (line.Length > 0 && line.Length + 1 + word.Length > 120)
        {
            lines.Add(line.ToString());
            line.Clear();
        }

        if (line.Length > 0)
        {
            line.Append(' ');
        }

        line.Append(word);
    }

    if (line.Length > 0)
    {
        lines.Add(line.ToString());
    }

    return string.Join("\n", lines);
}

static string Pascal(string name) =>
    string.Concat(Regex.Split(name, "[-_ ]").Where(p => p.Length > 0).Select(p => char.ToUpperInvariant(p[0]) + p[1..]));

static string FindRoot()
{
    for (var dir = new DirectoryInfo(Directory.GetCurrentDirectory()); dir is not null; dir = dir.Parent)
    {
        if (File.Exists(Path.Combine(dir.FullName, "Avonic.slnx")))
        {
            return dir.FullName;
        }
    }

    throw new InvalidOperationException("Run it inside the Avonic repository.");
}

sealed record Context(
    string TypeName,
    string ShortName,
    List<MemberDeclarationSyntax> Members,
    Dictionary<string, List<MemberDeclarationSyntax>> Types,
    Dictionary<string, HashSet<string>> Enums)
{
    public Dictionary<string, string> Names { get; } = new(StringComparer.Ordinal);

    static bool IsPublic(MemberDeclarationSyntax m) => m.Modifiers.Any(SyntaxKind.PublicKeyword);

    public PropertyDeclarationSyntax? OwnProperty(string name) =>
        Members.OfType<PropertyDeclarationSyntax>().FirstOrDefault(p => p.Identifier.Text == name && IsPublic(p));

    // Ionic's prop on Avonic's type: its own name, or the type's short name before it where Avalonia has the name
    // (name → IconName, swipeGesture → SegmentSwipeGesture). Not disabled (IsEnabled) or mode (not exposed), unless the
    // type declares a Disabled of its own.
    public PropertyDeclarationSyntax? Property(string ionicName) =>
        ionicName == "mode" ? null : OwnProperty(Pascal(ionicName)) ?? OwnProperty(ShortName + Pascal(ionicName));

    public EventDeclarationSyntax? EventDeclaration(string name) =>
        Members.OfType<EventDeclarationSyntax>().FirstOrDefault(e => e.Identifier.Text == name && IsPublic(e));

    public MemberDeclarationSyntax? Event(string name) =>
        (MemberDeclarationSyntax?)EventDeclaration(name)
        ?? Members.OfType<EventFieldDeclarationSyntax>().FirstOrDefault(e => IsPublic(e) && e.Declaration.Variables.Any(v => v.Identifier.Text == name));

    public IEnumerable<MethodDeclarationSyntax> Methods(string name) =>
        Members.OfType<MethodDeclarationSyntax>().Where(m => m.Identifier.Text == name && IsPublic(m));

    public FieldDeclarationSyntax? Field(string name) =>
        Members.OfType<FieldDeclarationSyntax>().FirstOrDefault(f => f.Declaration.Variables.Any(v => v.Identifier.Text == name));

    static string Pascal(string name) =>
        string.Concat(Regex.Split(name, "[-_ ]").Where(p => p.Length > 0).Select(p => char.ToUpperInvariant(p[0]) + p[1..]));
}
