import sys, os
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import arabic_reshaper
from bidi.algorithm import get_display
import imageio_ffmpeg

ROOT = r"C:\Users\(msi)\Documents\Unity\GLUCOQUEST"
SHOTS = os.path.join(ROOT, "GlucoCare_Flutter_Handoff", "reference", "screenshots")
FONTS = os.path.join(ROOT, "GLUCOQUEST", "Assets", "GlucoCare", "Fonts")
OUT = os.path.join(ROOT, "GLUCOQUEST", "Promo", "GlucoCare_reel_landscape_ar_silent.mp4")
PREVIEW = len(sys.argv) > 1 and sys.argv[1] == "preview"

W, H, FPS = 1920, 1080, 30
BG_TOP, BG_BOT = (246, 245, 241), (227, 237, 231)
INK, MUTED, GREEN, BEZEL = (27, 43, 35), (84, 99, 91), (63, 107, 87), (24, 28, 26)

def F(weight, size): return ImageFont.truetype(os.path.join(FONTS, "IBMPlexSansArabic", f"IBMPlexSansArabic-{weight}.ttf"), size)
def LF(size): return ImageFont.truetype(os.path.join(FONTS, "Inter", "Inter-SemiBold.ttf"), size)
def ar(t): return get_display(arabic_reshaper.reshape(t))
def ease(t): t = max(0.0, min(1.0, t)); return 1 - (1 - t) ** 3

def with_alpha(img, a):
    if a >= 0.999: return img
    out = img.copy(); out.putalpha(out.getchannel("A").point(lambda v: int(v * max(0, a)))); return out

def rounded_mask(size, r):
    m = Image.new("L", size, 0); ImageDraw.Draw(m).rounded_rectangle([0, 0, size[0] - 1, size[1] - 1], r, fill=255); return m

g = np.linspace(0, 1, H)[:, None, None]
BG = Image.fromarray((np.array(BG_TOP) * (1 - g) + np.array(BG_BOT) * g).repeat(W, axis=1).astype(np.uint8), "RGB").convert("RGBA")

def text_layer(lines, anchor="center", x=None):
    layer = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(layer)
    for t, f, c, y in lines:
        s = ar(t); w = d.textlength(s, font=f)
        px = (W - w) / 2 if anchor == "center" else (x - w)
        d.text((px, y), s, font=f, fill=c + (255,))
    return layer

splash = Image.open(os.path.join(SHOTS, "05_onboarding", "P8_ar_916_L_splash.png")).convert("RGBA")
def rounded_mask_img(img, r): img.putalpha(rounded_mask(img.size, r)); return img
ICON = rounded_mask_img(splash.crop((399, 600, 682, 883)), 42)

def phone(rel, screen_w):
    shot = Image.open(os.path.join(SHOTS, rel)).convert("RGB")
    sh = int(shot.height * screen_w / shot.width)
    shot = shot.resize((screen_w, sh), Image.LANCZOS)
    pad = max(12, screen_w // 26); r = screen_w // 8
    pw, ph = screen_w + 2 * pad, sh + 2 * pad
    p = Image.new("RGBA", (pw, ph), (0, 0, 0, 0))
    ImageDraw.Draw(p).rounded_rectangle([0, 0, pw - 1, ph - 1], r + pad, fill=BEZEL + (255,))
    p.paste(shot, (pad, pad), rounded_mask((screen_w, sh), r))
    m = 50
    out = Image.new("RGBA", (pw + 2 * m, ph + 2 * m), (0, 0, 0, 0))
    ImageDraw.Draw(out).rounded_rectangle([m, m + 22, m + pw, m + 22 + ph], r + pad, fill=(20, 40, 30, 60))
    out = out.filter(ImageFilter.GaussianBlur(22)); out.alpha_composite(p, (m, m))
    return out

T1, T2 = F("SemiBold", 70), F("Regular", 40)
BRAND = LF(34)

def brand_layer():
    l = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(l)
    l.alpha_composite(ICON.resize((48, 48), Image.LANCZOS), (56, 46))
    d.text((116, 50), "GlucoCare", font=BRAND, fill=INK + (255,))
    return l
BRAND_L = brand_layer()

# ---------- scene builders ----------
def phones_scene(files, title, sub, length, screen_w=None):
    n = len(files)
    screen_w = 420  # height-limited: keeps every phone inside the 1080 frame
    phs = [phone(f, screen_w) for f in files]
    gap = 10
    total = sum(p.width for p in phs) + gap * (n - 1)
    x0 = (W - total) // 2
    xs = []
    for p in phs: xs.append(x0); x0 += p.width + gap
    cap = text_layer([(title, T1, INK, 34), (sub, T2, MUTED, 128)])
    top = 205
    # RTL storytelling: phones enter right-to-left
    order = list(range(n))[::-1]
    def frame(t):
        f = BG.copy()
        z = 1.0 + 0.03 * (t / length)
        for k, i in enumerate(order):
            a = ease((t - 0.12 * k) / 0.6)
            p = phs[i]
            if not PREVIEW and z > 1.001:
                p = p.resize((int(p.width * z), int(p.height * z)), Image.BILINEAR)
            cx = xs[i] + phs[i].width / 2 + (xs[i] + phs[i].width / 2 - W / 2) * (z - 1) * 0.8
            x = int(cx - p.width / 2)
            y = int(top + 60 * (1 - a) - (p.height - phs[i].height) * 0.15)
            f.alpha_composite(with_alpha(p, a), (x, y))
        f.alpha_composite(with_alpha(cap, ease((t - 0.1) / 0.5)))
        f.alpha_composite(BRAND_L)
        return f
    return frame, length

def opening(length):
    def frame(t):
        f = BG.copy(); a = ease(t / 0.8)
        ic = ICON.resize((220, 220), Image.LANCZOS)
        f.alpha_composite(with_alpha(ic, a), ((W - 220) // 2, int(230 + 30 * (1 - a))))
        l = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(l)
        tw = d.textlength("GlucoCare", font=LF(120)); d.text(((W - tw) / 2, 490), "GlucoCare", font=LF(120), fill=INK + (255,))
        f.alpha_composite(with_alpha(l, ease((t - 0.3) / 0.7)))
        f.alpha_composite(with_alpha(text_layer([("تطبيق لإدارة السكري، عملته عشان أبوي", F("Medium", 58), GREEN, 690)]), ease((t - 1.0) / 0.8)))
        return f
    return frame, length

def ecg_points(w, y0, amp):
    xs = np.linspace(0, w, 600); ys = np.zeros_like(xs)
    for c in (0.22, 0.55, 0.88):
        u = (xs / w - c) * 40
        ys += -amp * np.exp(-(u * 3) ** 2) + amp * 0.35 * np.exp(-((u + 0.35) * 5) ** 2) + amp * 0.18 * np.exp(-((u - 0.9) * 2.5) ** 2)
    return list(zip(xs, y0 + ys))

ECG = ecg_points(1500, 0, 120)
def story(length):
    l1 = text_layer([("سنة 2024… جلطة قلبية، وبعدها سكري", F("SemiBold", 76), INK, 330)])
    l2 = text_layer([("بدّي إشي يسهّل عليه كل يوم", F("Medium", 62), GREEN, 520)])
    def frame(t):
        f = BG.copy()
        d = ImageDraw.Draw(f)
        k = int(len(ECG) * min(1, t / 3.0))
        pts = [(W - 210 - x, 850 + y) for x, y in ECG[:k]]   # draws right-to-left
        if len(pts) > 1: d.line(pts, fill=(63, 107, 87, 110), width=5, joint="curve")
        f.alpha_composite(with_alpha(l1, ease((t - 0.2) / 0.8)))
        f.alpha_composite(with_alpha(l2, ease((t - 2.6) / 0.8)))
        return f
    return frame, length

def privacy(length):
    ph = phone("05_onboarding/P8_ar_916_L_disclaimer.png", 420)
    head = text_layer([("خصوصية وأمان", T1, INK, 190)], anchor="right", x=1780)
    items = ["بياناتك مشفّرة على جوالك", "ما بشخّص وما بقترح جرعات", "التطبيق ما بغني عن استشارة الطبيب"]
    def frame(t):
        f = BG.copy(); a = ease(t / 0.6)
        f.alpha_composite(with_alpha(ph, a), (180, int(110 + 50 * (1 - a))))
        f.alpha_composite(with_alpha(head, ease((t - 0.1) / 0.5)))
        for i, s in enumerate(items):
            b = ease((t - 0.5 - 0.45 * i) / 0.5)
            card = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(card)
            y = 360 + i * 170
            d.rounded_rectangle([860, y, 1780, y + 130], 40, fill=(255, 255, 255, 240), outline=(214, 226, 218, 255), width=2)
            d.ellipse([1690, y + 43, 1734, y + 87], fill=GREEN + (255,))
            d.line([(1700, y + 66), (1709, y + 75), (1725, y + 56)], fill=(255, 255, 255, 255), width=5)
            txt = ar(s); fnt = F("Medium", 46); tw = d.textlength(txt, font=fnt)
            d.text((1660 - tw, y + 30), txt, font=fnt, fill=INK + (255,))
            f.alpha_composite(with_alpha(card, b), (int(-40 * (1 - b)), 0))
        f.alpha_composite(BRAND_L)
        return f
    return frame, length

def heart(size, fill, outline):
    s = 4 * size; im = Image.new("RGBA", (s, s), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    r = s * 0.27
    for cx in (s * 0.3, s * 0.7): d.ellipse([cx - r, s * 0.32 - r, cx + r, s * 0.32 + r], fill=fill)
    d.polygon([(s * 0.06, s * 0.42), (s * 0.94, s * 0.42), (s * 0.5, s * 0.92)], fill=fill)
    im = im.resize((size, size), Image.LANCZOS)
    sh = Image.new("RGBA", (size + 20, size + 20), (0, 0, 0, 0))
    sh.alpha_composite(Image.new("RGBA", (size, size), outline[:3] + (0,)), (10, 10))
    a = im.getchannel("A"); glow = Image.new("RGBA", (size + 20, size + 20), (0, 0, 0, 0))
    glow.paste(Image.new("RGBA", (size, size), outline), (10, 12), a)
    glow = glow.filter(ImageFilter.GaussianBlur(5)); glow.alpha_composite(im, (10, 10))
    return glow
HEART = heart(84, (255, 255, 255, 255), (63, 107, 87, 255))

def closing(length):
    def frame(t):
        f = BG.copy()
        f.alpha_composite(with_alpha(ICON.resize((150, 150), Image.LANCZOS), ease(t / 0.6)), ((W - 150) // 2, 120))
        l = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(l)
        tw = d.textlength("GlucoCare", font=LF(64)); d.text(((W - tw) / 2, 290), "GlucoCare", font=LF(64), fill=INK + (255,))
        f.alpha_composite(with_alpha(l, ease((t - 0.2) / 0.6)))
        f.alpha_composite(with_alpha(text_layer([("متوفر الآن على Google Play", F("SemiBold", 64), INK, 430)]), ease((t - 0.5) / 0.6)))
        u = Image.new("RGBA", (W, H), (0, 0, 0, 0)); du = ImageDraw.Draw(u)
        url = "play.google.com/store/apps/details?id=com.robinhood.glucocare"
        fu = ImageFont.truetype(os.path.join(FONTS, "Inter", "Inter-Medium.ttf"), 36)
        uw = du.textlength(url, font=fu)
        du.rounded_rectangle([(W - uw) / 2 - 36, 548, (W + uw) / 2 + 36, 618], 35, fill=(255, 255, 255, 235), outline=(214, 226, 218, 255), width=2)
        du.text(((W - uw) / 2, 560), url, font=fu, fill=GREEN + (255,))
        f.alpha_composite(with_alpha(u, ease((t - 0.8) / 0.6)))
        b = ease((t - 1.6) / 0.9)
        msg = text_layer([("إلك يا أبوي", F("SemiBold", 84), INK, 730)])
        f.alpha_composite(with_alpha(msg, b))
        mw = ImageDraw.Draw(Image.new("RGBA", (1, 1))).textlength(ar("إلك يا أبوي"), font=F("SemiBold", 84))
        f.alpha_composite(with_alpha(HEART, b), (int((W - mw) / 2 - 120), 752))
        return f
    return frame, length

SCENES = [
    opening(5.5),
    story(6.5),
    phones_scene(["01_home/P4_ar_916_L_Header.png", "07_activity_reports_reminders/M2_ar_916_L_home_today.png", "01_home/P4_ar_916_L_Card_Trend.png"],
                 "كل يومه بنظرة وحدة", "آخر قراءة، ملخّص اليوم، واتجاه السكر", 7.5),
    phones_scene(["02_glucose/P5_ar_916_L_editor.png", "02_glucose/P5fix_ar_L_history.png", "02_glucose/P5_ar_916_L_stats.png"],
                 "قياسات السكر", "تسجيل سريع، سجل كامل، وإحصائيات واضحة", 5.0),
    phones_scene(["02_glucose/P5_ar_916_L_safety.png"],
                 "تنبيه أمان للقراءات الخطرة", "معلومة عامة واضحة، مش نصيحة طبية", 4.5),
    phones_scene(["03_meds/P6_ar_916_L_today.png", "03_meds/P6_ar_916_L_dosesheet.png", "03_meds/P6_ar_916_L_recorded.png"],
                 "الأدوية بمواعيدها", "جدول اليوم، تسجيل التناول، ونسبة الالتزام", 7.5),
    phones_scene(["04_nutrition/P7_ar_916_L_top.png", "04_nutrition/P7_ar_916_L_sheet_start.png", "04_nutrition/P7_ar_916_L_summary.png"],
                 "الوجبات والكربوهيدرات", "أكلاتنا موجودة: خبز عربي، حمص، فلافل، تمر", 7.5),
    phones_scene(["07_activity_reports_reminders/M2_ar_916_L_activity.png", "07_activity_reports_reminders/M2_ar_916_L_reports.png", "07_activity_reports_reminders/M2_ar_916_L_profile_reminders.png"],
                 "نشاط، تقارير، وتذكيرات", "دقائق المشي، تقرير للطبيب، وتذكير بالمواعيد", 6.5),
    phones_scene(["01_home/P4_en_916_L_Header.png", "01_home/P4_ar_916_L_Header.png"],
                 "عربي وإنجليزي", "خط كبير وواضح، وسهل على كبار السن", 5.5, screen_w=460),
    privacy(5.5),
    closing(6.0),
]
XF = 0.5

starts, t0 = [], 0.0
for i, (_, ln) in enumerate(SCENES):
    starts.append(t0); t0 += ln - (XF if i < len(SCENES) - 1 else 0)
TOTAL = t0

def frame_at(T):
    act = [(fn, T - s) for (fn, ln), s in zip(SCENES, starts) if s <= T < s + ln]
    if not act: fn, ln = SCENES[-1]; return fn(ln - 1e-3)
    if len(act) == 1: return act[0][0](act[0][1])
    (fa, ta), (fb, tb) = act[0], act[1]
    return Image.blend(fa(ta), fb(tb), ease(tb / XF))

if PREVIEW:
    pdir = os.path.join(os.path.dirname(os.path.abspath(__file__)), "reel_preview"); os.makedirs(pdir, exist_ok=True)
    for i, ((_, ln), s) in enumerate(zip(SCENES, starts)):
        frame_at(s + ln - XF - 0.2).convert("RGB").save(os.path.join(pdir, f"r{i:02d}.png"))
    print("total", round(TOTAL, 2)); sys.exit()

n = int(round(TOTAL * FPS))
w = imageio_ffmpeg.write_frames(OUT, (W, H), fps=FPS, codec="libx264", pix_fmt_out="yuv420p", quality=None, bitrate=None,
                                output_params=["-crf", "18", "-preset", "medium"], macro_block_size=1)
w.send(None)
for i in range(n):
    w.send(np.asarray(frame_at(i / FPS).convert("RGB")).tobytes())
    if i % 300 == 0: print(f"{i}/{n}", flush=True)
w.close()
print("done", round(TOTAL, 2))
