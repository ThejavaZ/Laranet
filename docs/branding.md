# Branding

This page documents the Laranet visual identity and the assets used across the
repository, the documentation, and the published NuGet packages.

All assets live in [`assets/branding`](../assets/branding).

## Logo and banner

The new horizontal logo on white is the default mark for light backgrounds, and the
dark banner is used for hero sections and dark surfaces.

![Laranet horizontal logo on white](../assets/branding/laranet-logo-horizontal-on-white.png)

![Laranet dark banner](../assets/branding/laranet-banner-dark-remake.webp)

## Icon

The new rounded app icon is the square mark for application icons and small spaces
where the wordmark would not be legible.

![Laranet app icon](../assets/branding/laranet-app-icon.png)

NuGet packages currently publish `laranet_icon_out_wallpaper.png` (legacy icon).
Switching to `laranet-app-icon.png` requires updating `Directory.Build.props` and
`.github/scripts/verify-packages.sh` as part of a documented release.

## Current assets

| Asset | Format | Intended use |
| --- | --- | --- |
| `laranet-logo-horizontal-on-white.png` | PNG | Primary horizontal logo on light backgrounds. |
| `laranet-banner-dark-remake.webp` | WebP | Hero banner and dark surfaces. |
| `laranet-logo-dark.png` | PNG | Horizontal logo variant for dark themes. |
| `laranet-logo-light (1).png` | PNG | Alternative light-background variant. |
| `laranet-app-icon.png` | PNG | Rounded square app icon. |
| `laranet-monogram-l.png` | PNG | Monogram mark. |
| `laranet-icon-1024.png`, `laranet-icon-512.png`, `laranet-icon-192.png`, `laranet-icon-180.png` | PNG | App icon sizes. |
| `favicon.ico` | ICO | Browser favicon. |
| `media-generation-modern-flat-vector-logo-for-a-0-eaf2a2f6-3991-4489-adf0-6009601addcf.webp` | WebP | Source / extended artwork. |

## Legacy assets (kept for reference)

The first-generation identity remains in `assets/branding` as a record of the original
brand; do not use it for new surfaces.

- `laranet_horizontal_logo.png`
- `laranet_icon_out_wallpaper.png`, `laranet_icon_out_wallpaper.svg`
- `laranet_icon.png`, `laranet_iso_type.png`, `laranet_monocromatic.png`
- `laranet_dark.png`, `laranet_white.png`

## Usage guidelines

- Keep the original aspect ratio. Do not stretch or squash an asset.
- Leave clear space around the logo. Do not place text directly against it.
- Use the light-background logo on white or light surfaces and the dark or banner
  variants on dark surfaces.
- Do not recolor, rotate, or add effects to the mark.
- Do not embed the logo in a way that suggests endorsement by an unrelated project.

## Where the brand appears

| Location | Asset |
| --- | --- |
| [`README.md`](../README.md) | `laranet-banner-dark-remake.webp` (dark mode) and `laranet-logo-horizontal-on-white.png` (light mode) |
| [`docs/README.md`](README.md) | `laranet-logo-horizontal-on-white.png` |
| NuGet packages | `laranet_icon_out_wallpaper.png` (legacy, pending switch) |
| This page | New logo, banner, icon, and asset inventory |

## Changing the brand

The icon and logo are part of the public identity of the project. Treat a change as
a documented design decision:

1. Add the new assets in `assets/branding`. Keep previous assets as legacy reference
   unless removal is explicitly approved.
2. Update the package icon reference in `Directory.Build.props` if the icon file
   changes.
3. Update the `.nuspec` validation in
   [`.github/scripts/verify-packages.sh`](../.github/scripts/verify-packages.sh).
4. Update this page and any page that embeds the affected asset.
5. Rebuild and pack the packages to confirm that the icon is included.

## Related

- [Documentation index](README.md)
- [Roadmap: branding and identity](roadmap/README.md#branding-and-identity)
