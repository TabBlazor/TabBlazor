# IconGenerator

Regenerates the icon and flag classes the docs site uses. Everything it needs is
downloaded when it runs — nothing from upstream is committed here.

## Tabler icons

```bash
dotnet run --project Icons/IconGenerator -- tabler-icons                   # latest release
dotnet run --project Icons/IconGenerator -- tabler-icons --version 3.60.0  # a specific one
```

Writes two files to `docs/Tabler.Docs/Icons/`:

| File | Contents |
|---|---|
| `TablerIcons.cs` | One `IIconType` property per icon, then `[Obsolete]` shims for names Tabler has retired |
| `TablerIconsMetadata.cs` | Packed search rows: `PropertyName\|name\|category\|version\|tags` |

Sources, all for the same release:

- `@tabler/icons-sprite` — `dist/tabler-sprite.svg` and `dist/tabler-sprite-filled.svg`.
  Filled icons used to live in the main sprite and now have their own, so both are read.
- `@tabler/icons` — `icons.json`, for the category, tags and first-seen version.
- `tabler/tabler-icons` — `aliases.json`, which is not in the npm package. Retired names
  become `[Obsolete]` properties pointing at the icon that replaced them, so a rename
  upstream does not break callers. A rename listed for outline is applied to the filled
  icon of the same name too.

An alias is emitted only when its target exists in that release, so a shim never points
at nothing. Anything upstream removes outright does disappear — worth a look at the
diff when bumping across many releases.

## Flags and Material Design icons

```bash
dotnet run --project Icons/IconGenerator -- tabler-flags     # docs/Tabler.Docs/Flags/Flags.cs
dotnet run --project Icons/IconGenerator -- material-icons   # docs/Tabler.Docs/Icons/MDIcons.cs
```

`material-icons` downloads every icon as its own request and takes a while.

`--output <dir>` writes somewhere other than the repository defaults.

## Automation

`.github/workflows/update-icons.yml` runs `tabler-icons` on the first of each month,
builds, and opens a PR when the output changed. It also takes a version through
*Run workflow*.

## Note

The generator deliberately references `src/TabBlazor` and not `docs/Tabler.Docs`:
referencing the docs site would make the generator unbuildable whenever its own output
does not compile.
