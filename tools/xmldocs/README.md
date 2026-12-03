# XML docs

The packages carry an XML doc file each (`GenerateDocumentationFile` in `Avonic.Components` and `Avonic.Themes`), for an
app's IntelliSense. Every public member needs a comment: a missing one is warning CS1591, and warnings are errors.

`fill.cs`, a C# file-based app, writes the comments that can be written from a source:

```sh
dotnet run tools/xmldocs/fill.cs            # writes them
dotnet run tools/xmldocs/fill.cs -- --check # writes nothing; lists what it would write, exit 1 if anything
```

It needs `npm install` first, for `node_modules/@ionic/docs/core.json`.

- **Ionic's members** take Ionic's own docs, word for word: a prop's text on its CLR property, an event's on its CLR event, a
  method's on its method, a slot's on `Content`, `Items` or `<Name>Content`. The component is `Avonic` and its tag in Pascal case,
  and a member is found by the mapping rules in `CLAUDE.md`: `fooBar` is `FooBar`, or the type's short name before it where
  Avalonia has the name (`name` is `IconName`); `mode` is left out. Ionic's Markdown becomes XML: a name in backticks a
  `<see cref>` to Avonic's member, type or (before "slot") content property, a quoted value of an enum prop its enum member,
  `true`, `false` and `null` (and `undefined`, as `null`) langwords, a link an href, paragraphs and lists. Where the property's
  `XxxProperty` field already had a note of Avonic's beyond restating Ionic, it goes in `<remarks>`.
- **The forms .NET and Avalonia use** elsewhere: `<inheritdoc/>` on an override; "Defines the X property" on an Avalonia
  property's field, and "Defines the X event" on a routed event's; the attached property's `Get`/`Set` accessors; a
  constructor; an enum member that stands for an Ionic value, as that value.

It only adds: a member that has a comment keeps it, so Ionic's text can be edited where Avonic differs, and a run after a new
control fills only that control's members. Where Avonic differs, Ionic's summary stays as Ionic wrote it, and the difference
goes in `<remarks>`, unless the summary is plainly wrong for Avonic: web-only text (custom HTML, `mode`, the router, a promise
where Avonic returns the value) is adapted by hand, from the control's README. Avonic's own members, with no Ionic text, are
written by hand.
