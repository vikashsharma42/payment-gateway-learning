# Image sourcing (Windows)

`Get-DineBookImages.ps1` finds commercially usable restaurant, dish and sign-in photos on Pexels,
converts them to WebP and writes their credits. It runs on your Windows machine. The build sandbox has no internet access.

## What it produces

| Output | Source of the name |
|---|---|
| `DineBook.Web.Admin\wwwroot\img\restaurant\<slug>.webp` | Restaurant names in `DiningSeeder.cs`, slugged the same way as `RestaurantSlug.FromName` (`spice-route`, `chai-co`) |
| `DineBook.Web.Admin\wwwroot\img\dishes\<photo-seed>.webp` | The `PhotoSeed` of each dish, which is the file name the app already stores in `ImageUrl` |
| `DineBook.Web.Admin\wwwroot\img\auth\signin.webp`, `register.webp`, `admin-login.webp` | Fixed names the CSS already uses |
| `docs\image-credits.md` | Source URL, photographer, licence and download date (or `image-credits.pexels.md` if the file exists) |
| `tools\image-sourcing\report.json` | Status of every target, including those not downloaded |

Dish file names use the photo seed, not the display name. The app reads that name, so using it avoids a database change. `Bottled Water` is saved as `bottled-water.webp`, for example.

## Setup (once)

1. **Windows PowerShell 5.1 (built in) or PowerShell 7.** Both work.
2. **Pexels API key.** Create a free account at https://www.pexels.com/api/ and copy your key. Store it as an environment variable, so it is never written into a file:
   ```powershell
   setx PEXELS_API_KEY "paste-your-key-here"
   ```
   Open a new PowerShell window afterwards, because `setx` only affects new sessions.
3. **WebP encoder.** Download the Windows build of libwebp from https://developers.google.com/speed/webp/download, extract it, and tell the script where `cwebp.exe` is:
   ```powershell
   setx CWEBP_PATH "C:\tools\libwebp\bin\cwebp.exe"
   ```
   ImageMagick (`magick.exe`) also works if it is on PATH.

## Run

From the project folder (the one that contains `DineBook.slnx`):

```powershell
# 1. Search and check only. Nothing is downloaded or written.
powershell -ExecutionPolicy Bypass -File .\tools\image-sourcing\Get-DineBookImages.ps1 -DryRun

# 2. Download, convert and write the credits (keeps any existing image files).
powershell -ExecutionPolicy Bypass -File .\tools\image-sourcing\Get-DineBookImages.ps1

# 3. Only if you want existing images and docs\image-credits.md replaced.
powershell -ExecutionPolicy Bypass -File .\tools\image-sourcing\Get-DineBookImages.ps1 -Overwrite
```

Read the summary at the end. Anything marked `no-match`, `error` or `duplicate` was not downloaded, and no unrelated photo was used in its place.

## What the script checks

- The photo comes from pexels.com, and its source width is at least 1200 px.
- Each Pexels photo is used for only one image.
- For dishes, the photo's description must contain a word from the dish name. Otherwise the dish is reported as `no-match`.
- The download is a real JPEG or PNG, at least 20 KB and 800 px wide.
- The file is not byte-identical to an image already saved in the same run.
- After conversion, the output starts with the WebP `RIFF....WEBP` header.
- Failed searches and downloads are retried up to 3 times. Existing files are never replaced without `-Overwrite`.

## Licence

Pexels photos are covered by the Pexels License (https://www.pexels.com/license/), which allows free commercial use. Attribution is not required, but the script records each photographer in `docs\image-credits.md`.
The licence applies to all Pexels content, and the script does not inspect each photo's terms. Before publishing, look at each photo page listed in the credits file.
If a photo shows a recognisable person, a brand or a trademark, check the release conditions on its page.

## After a successful run

Tell the developer or assistant the run finished. The next steps are:
1. Review the photos in `wwwroot\img`. The keyword check is automatic, so a person should confirm each image.
2. Remove the hotlinked Wikimedia photos in `RealPhotos.cs` and the `commons.wikimedia.org` backgrounds in `site.css`. Otherwise those photos still override the new files.
3. Update `baseline.txt` and `docs/changelog.md`.
