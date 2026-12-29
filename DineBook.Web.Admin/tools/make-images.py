#!/usr/bin/env python3
"""
Creates the DineBook picture files in wwwroot/img as WebP, one per name:

  img/dishes/<dish-photo-seed>.webp   one per dish (name from Infrastructure/Database/DiningSeeder.cs)
  img/dishes/default.webp             used when a dish has no photo
  img/auth/signin.webp                sign-in pages (LocationLogin)
  img/auth/register.webp              registration page
  img/auth/admin-login.webp           administrator sign-in
  img/restaurant/hero.webp            fallback for a restaurant without its own picture
  img/restaurant/<restaurant-slug>.webp  one per restaurant (slug rule: RestaurantSlug.FromName)

These are generated placeholder pictures: colour, a shape and the dish name. They are NOT photographs.
To use real photographs, save a JPEG or PNG with the same name (for example img/dishes/samosa.jpg or
img/restaurant/spice-route.jpg), then run tools/optimize-images.sh, which writes the -400 and -800 copies the
ResponsiveImage helper uses. The file name is what links a photo to a dish or restaurant, so keep it exactly.

Usage (from the DineBook.Web.Admin folder):  python3 tools/make-images.py
Needs Pillow (pip install pillow). Run it on your own machine; it is not part of the app build.
"""
import json
import os
import sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
WWW = os.path.normpath(os.path.join(HERE, "..", "wwwroot", "img"))

DISHES = json.loads(open(os.path.join(HERE, "dish-list.json"), encoding="utf-8").read())

CATEGORY_COLOUR = {
    "Starters": (194, 65, 12), "Mains": (154, 52, 18), "Rice": (180, 120, 10),
    "Rolls": (21, 128, 61), "Breads": (161, 98, 7), "Drinks": (14, 116, 144),
    "Desserts": (190, 24, 93), "": (87, 83, 78),
}

RESTAURANTS = {"spice-route": (176, 46, 20), "chai-co": (92, 64, 36)}

FONT_BOLD = ["/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",
             "/Library/Fonts/Arial Bold.ttf", "C:/Windows/Fonts/arialbd.ttf"]
FONT_REG = ["/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
            "/Library/Fonts/Arial.ttf", "C:/Windows/Fonts/arial.ttf"]


def font(paths, size):
    for p in paths:
        if os.path.exists(p):
            return ImageFont.truetype(p, size)
    return ImageFont.load_default()


def gradient(w, h, top, bottom):
    img = Image.new("RGB", (w, h), top)
    px = img.load()
    for y in range(h):
        t = y / (h - 1)
        c = tuple(int(top[i] + (bottom[i] - top[i]) * t) for i in range(3))
        for x in range(w):
            px[x, y] = c
    return img


def lighter(c, amount=0.35):
    return tuple(int(v + (255 - v) * amount) for v in c)


def darker(c, amount=0.3):
    return tuple(int(v * (1 - amount)) for v in c)


def wrap(draw, text, fnt, max_width):
    words, lines, line = text.split(), [], ""
    for word in words:
        trial = (line + " " + word).strip()
        if draw.textlength(trial, font=fnt) <= max_width:
            line = trial
        else:
            if line:
                lines.append(line)
            line = word
    if line:
        lines.append(line)
    return lines


def save(img, relative):
    path = os.path.join(WWW, relative)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    img.save(path, "WEBP", quality=80, method=6)
    print("wrote", os.path.relpath(path, os.path.join(HERE, "..")))


def dish_image(name, category):
    w, h = 800, 600
    base = CATEGORY_COLOUR.get(category, CATEGORY_COLOUR[""])
    img = gradient(w, h, lighter(base, 0.25), darker(base, 0.25))
    d = ImageDraw.Draw(img, "RGBA")
    # A plate seen from above
    cx, cy, r = w // 2, h // 2 + 20, 215
    d.ellipse((cx - r - 18, cy - r - 18, cx + r + 18, cy + r + 18), fill=(0, 0, 0, 60))
    d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=(250, 248, 244, 235))
    d.ellipse((cx - r + 40, cy - r + 40, cx + r - 40, cy + r - 40), outline=(220, 212, 200, 255), width=6)
    # Name, centred on the plate
    title = font(FONT_BOLD, 54)
    lines = wrap(d, name, title, 330)
    total = len(lines) * 66
    y = cy - total // 2
    for line in lines:
        tw = d.textlength(line, font=title)
        d.text((cx - tw / 2, y), line, font=title, fill=darker(base, 0.45))
        y += 66
    return img


def auth_image(kind):
    w, h = 1200, 900
    if kind == "signin":
        img = gradient(w, h, (246, 232, 214), (222, 190, 160))
        d = ImageDraw.Draw(img, "RGBA")
        # A cup with steam, on a saucer
        d.ellipse((330, 560, 870, 640), fill=(120, 80, 50, 90))
        d.ellipse((360, 520, 840, 600), fill=(255, 255, 255, 255), outline=(200, 190, 180, 255), width=4)
        d.rectangle((400, 330, 800, 540), fill=(255, 255, 255, 255))
        d.pieslice((360, 230, 840, 530), 0, 180, fill=(255, 255, 255, 255))
        d.ellipse((400, 230, 800, 290), fill=(120, 70, 35, 255))
        for x in (500, 600, 700):
            d.arc((x - 40, 110, x + 40, 260), 200, 340, fill=(160, 110, 80, 200), width=10)
        return img
    if kind == "register":
        img = gradient(w, h, (214, 239, 233), (126, 196, 181))
        d = ImageDraw.Draw(img, "RGBA")
        # A menu card with a table and a plate
        d.rounded_rectangle((300, 140, 900, 720), radius=36, fill=(255, 255, 255, 245))
        for i, y in enumerate((220, 300, 380, 460, 540)):
            d.rounded_rectangle((360, y, 600, y + 26), radius=12, fill=(40, 110, 95, 230))
            d.rounded_rectangle((630, y, 840, y + 26), radius=12, fill=(160, 210, 198, 255))
        d.ellipse((360, 600, 560, 800), fill=(40, 110, 95, 220))
        d.ellipse((400, 640, 520, 760), fill=(255, 255, 255, 255))
        return img
    # admin-login
    img = gradient(w, h, (30, 41, 59), (71, 85, 105))
    d = ImageDraw.Draw(img, "RGBA")
    # A dashboard: bars and a line
    d.rounded_rectangle((220, 160, 980, 740), radius=34, fill=(255, 255, 255, 28), outline=(255, 255, 255, 60), width=3)
    heights = (180, 290, 230, 380, 330, 430)
    for i, hgt in enumerate(heights):
        x = 300 + i * 100
        d.rounded_rectangle((x, 700 - hgt, x + 56, 700), radius=10, fill=(129, 140, 248, 230))
    points = [(300, 560), (400, 470), (500, 500), (600, 400), (700, 430), (800, 330), (900, 300)]
    d.line(points, fill=(253, 224, 71, 255), width=10, joint="curve")
    return img


def restaurant_image(colour):
    w, h = 1600, 900
    img = gradient(w, h, lighter(colour, 0.15), darker(colour, 0.35))
    d = ImageDraw.Draw(img, "RGBA")
    # Round lamps and a counter
    for x in (260, 800, 1340):
        d.ellipse((x - 120, 120, x + 120, 360), fill=(255, 220, 150, 70))
        d.ellipse((x - 40, 180, x + 40, 260), fill=(255, 236, 190, 230))
    d.rectangle((0, 700, w, h), fill=(0, 0, 0, 70))
    return img


def main():
    if not os.path.isdir(WWW):
        sys.exit("wwwroot/img not found: run this from the DineBook.Web.Admin folder")

    for dish in DISHES:
        if dish["seed"] == "default":
            save(dish_image("Dish", ""), "dishes/default.webp")
        else:
            save(dish_image(dish["name"], dish["category"]), f"dishes/{dish['seed']}.webp")

    save(auth_image("signin"), "auth/signin.webp")
    save(auth_image("register"), "auth/register.webp")
    save(auth_image("admin-login"), "auth/admin-login.webp")

    save(restaurant_image((120, 60, 40)), "restaurant/hero.webp")
    for slug, colour in RESTAURANTS.items():
        save(restaurant_image(colour), f"restaurant/{slug}.webp")


if __name__ == "__main__":
    main()
