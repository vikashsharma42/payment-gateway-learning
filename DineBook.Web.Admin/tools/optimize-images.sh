#!/usr/bin/env bash
# Creates AVIF and WebP copies, 400 and 800 pixels wide, of every JPEG and PNG photo under wwwroot/img.
# The ResponsiveImage helper uses these copies automatically. Images are never enlarged, and the original
# file stays in place as the fallback for browsers without AVIF or WebP.
#
# Requires ImageMagick 7 (magick) built with AVIF and WebP support.
# Usage, from the DineBook.Web.Admin folder:  tools/optimize-images.sh [image-folder]
set -euo pipefail

FOLDER="${1:-wwwroot/img}"

if command -v magick >/dev/null 2>&1; then
    CONVERT=(magick)
elif command -v convert >/dev/null 2>&1; then
    CONVERT=(convert)
else
    echo "ImageMagick is required: install it, then run this script again." >&2
    exit 1
fi

WIDTHS=(400 800)
count=0

while IFS= read -r -d '' source; do
    base="${source%.*}"
    for width in "${WIDTHS[@]}"; do
        # ">" resizes only images larger than the target width
        "${CONVERT[@]}" "$source" -auto-orient -strip -resize "${width}x>" -quality 60 "${base}-${width}.avif"
        "${CONVERT[@]}" "$source" -auto-orient -strip -resize "${width}x>" -quality 75 "${base}-${width}.webp"
    done
    count=$((count + 1))
    echo "converted $source"
done < <(find "$FOLDER" -type f \( -iname '*.jpg' -o -iname '*.jpeg' -o -iname '*.png' \) -print0)

echo "Done: $count photo(s) converted."
