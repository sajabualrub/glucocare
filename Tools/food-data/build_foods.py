"""Builds Assets/GlucoCare/Data/foods.json from fdc_raw.json (USDA FoodData Central, public domain).
Every nutrient value and portion gram weight is copied from the cited FDC record; derived/proxy
items are marked reviewed=false with an explanation."""
import json, os, datetime

HERE = os.path.dirname(os.path.abspath(__file__))
raw = json.load(open(os.path.join(HERE, "fdc_raw.json"), encoding="utf-8"))
OUT = r"C:\Users\(msi)\Documents\Unity\GLUCOQUEST\GLUCOQUEST\Assets\GlucoCare\Data\foods.json"

# key: (nameEn, nameAr, category, [(fdc portion label prefix, labelEn, labelAr), ...])
FOODS = {
    "pita_white": ("Arabic bread, white (pita)", "خبز عربي أبيض", "grains",
        [('1.0 pita, small', "1 small loaf", "رغيف صغير"), ('1.0 pita, large', "1 large loaf", "رغيف كبير")]),
    "pita_wholewheat": ("Arabic bread, wholemeal (pita)", "خبز عربي أسمر", "grains",
        [('1.0 pita, small', "1 small loaf", "رغيف صغير"), ('1.0 pita, large', "1 large loaf", "رغيف كبير")]),
    "bread_white": ("White bread, sliced", "خبز أبيض شرائح", "grains", [('1.0 slice=', "1 slice", "شريحة واحدة")]),
    "rice_white": ("White rice, cooked", "أرز أبيض مطبوخ", "grains", [('1.0 cup', "1 cup", "كوب واحد")]),
    "rice_brown": ("Brown rice, cooked", "أرز بني مطبوخ", "grains", [('1.0 cup', "1 cup", "كوب واحد")]),
    "bulgur": ("Bulgur, cooked", "برغل مطبوخ", "grains", [('1.0 cup', "1 cup", "كوب واحد"), ('1.0 tbsp', "1 tablespoon", "ملعقة كبيرة")]),
    "pasta": ("Pasta, cooked", "معكرونة مطبوخة", "grains", [('1.0 cup penne', "1 cup", "كوب واحد")]),
    "oats": ("Oatmeal (oats cooked in water)", "شوفان مطبوخ بالماء", "grains", [('1.0 cup', "1 cup", "كوب واحد"), ('0.75 cup', "¾ cup", "ثلاثة أرباع كوب")]),
    "potato": ("Potato, boiled", "بطاطا مسلوقة", "grains",
        [('1.0 small', "1 small", "حبة صغيرة"), ('1.0 medium', "1 medium", "حبة متوسطة"), ('0.5 cup', "½ cup", "نصف كوب")]),
    "cornflakes": ("Corn flakes", "رقائق الذرة", "grains", [('1.0 cup', "1 cup", "كوب واحد")]),
    "hummus": ("Hummus", "حمص بالطحينة", "dishes", [('1.0 tbsp', "1 tablespoon", "ملعقة كبيرة")]),
    "falafel": ("Falafel", "فلافل", "dishes", [('1.0 patty', "1 piece", "قرص واحد")]),
    "ful": ("Ful medames (fava beans, boiled, plain)", "فول مدمس (مسلوق بدون إضافات)", "dishes", [('1.0 cup', "1 cup", "كوب واحد")]),
    "lentil_soup": ("Lentil soup", "شوربة عدس", "dishes", [('1 cup', "1 cup", "كوب واحد")]),
    "tabbouleh": ("Tabbouleh", "تبولة", "dishes", [('1 cup', "1 cup", "كوب واحد")]),
    "chickpeas": ("Chickpeas, boiled", "حمص حب مسلوق", "protein", [('1.0 cup', "1 cup", "كوب واحد")]),
    "lentils": ("Lentils, boiled", "عدس مسلوق", "protein", [('1.0 cup', "1 cup", "كوب واحد"), ('1.0 tbsp', "1 tablespoon", "ملعقة كبيرة")]),
    "milk_whole": ("Milk, whole", "حليب كامل الدسم", "dairy", [('1.0 cup', "1 cup", "كوب واحد")]),
    "milk_lowfat": ("Milk, low fat (1%)", "حليب قليل الدسم (1%)", "dairy", [('1.0 cup', "1 cup", "كوب واحد")]),
    "yogurt": ("Yogurt, plain", "لبن زبادي سادة", "dairy", [('1.0 cup', "1 cup", "كوب واحد"), ('1.0 container (6 oz)', "1 small pot (170 g)", "علبة صغيرة (170 غ)")]),
    "greek_yogurt": ("Greek yogurt, plain", "زبادي يوناني سادة", "dairy", []),
    "feta": ("Feta cheese", "جبنة فيتا", "dairy", [('1.0 oz', "1 slice (about 28 g)", "شريحة (نحو 28 غ)"), ('1.0 cup, crumbled', "1 cup, crumbled", "كوب مفتت")]),
    "egg": ("Egg, boiled", "بيض مسلوق", "protein", [('1.0 large', "1 large egg", "بيضة كبيرة")]),
    "chicken": ("Chicken breast, roasted", "صدر دجاج مشوي", "protein", [('0.5 breast', "½ breast", "نصف صدر"), ('1.0 cup, chopped', "1 cup, chopped", "كوب مقطع")]),
    "fish": ("Fish (tilapia), baked", "سمك بلطي مشوي", "protein", [('1.0 fillet', "1 fillet", "شريحة سمك")]),
    "tuna": ("Tuna in water, drained", "تونة بالماء مصفاة", "protein", [('1.0 can=165', "1 can", "علبة واحدة")]),
    "apple": ("Apple", "تفاح", "fruit", [('1.0 small', "1 small", "حبة صغيرة"), ('1.0 medium', "1 medium", "حبة متوسطة")]),
    "banana": ("Banana", "موز", "fruit", [('1.0 small', "1 small", "حبة صغيرة"), ('1.0 medium', "1 medium", "حبة متوسطة")]),
    "orange": ("Orange", "برتقال", "fruit", [('1.0 small', "1 small", "حبة صغيرة"), ('1.0 fruit', "1 medium", "حبة متوسطة")]),
    "dates_medjool": ("Dates, Medjool", "تمر مجهول", "fruit", [('1.0 date, pitted', "1 date", "تمرة واحدة")]),
    "dates_deglet": ("Dates, Deglet Noor", "تمر دقلة نور", "fruit", [('1.0 date, pitted', "1 date", "تمرة واحدة")]),
    "grapes": ("Grapes", "عنب", "fruit", [('10.0 grapes', "10 grapes", "10 حبات"), ('1.0 cup', "1 cup", "كوب واحد")]),
    "watermelon": ("Watermelon", "بطيخ", "fruit", [('1.0 cup, diced', "1 cup, diced", "كوب مكعبات")]),
    "tomato": ("Tomato", "طماطم", "vegetables", [('1.0 medium whole', "1 medium", "حبة متوسطة")]),
    "cucumber": ("Cucumber", "خيار", "vegetables", [('0.5 cup slices', "½ cup, sliced", "نصف كوب شرائح")]),
    "carrot": ("Carrot", "جزر", "vegetables", [('1.0 medium', "1 medium", "حبة متوسطة")]),
    "lettuce": ("Lettuce (romaine)", "خس", "vegetables", [('1.0 cup shredded', "1 cup, shredded", "كوب مقطع")]),
    "olives": ("Olives", "زيتون", "vegetables", [('1.0 large', "1 olive", "حبة زيتون")]),
    "orange_juice": ("Orange juice, fresh", "عصير برتقال طازج", "drinks", [('1.0 cup', "1 cup", "كوب واحد")]),
    "tea_black": ("Black tea, no sugar", "شاي بدون سكر", "drinks", [('1 cup', "1 cup", "كوب واحد")]),
    "cola": ("Cola (regular)", "مشروب كولا (عادي)", "drinks", [('1.0 can or bottle (12 fl oz)', "1 can (355 ml)", "علبة (355 مل)")]),
    "baklava": ("Baklava", "بقلاوة", "sweets", [('1 piece', "1 piece", "قطعة واحدة")]),
    "honey": ("Honey", "عسل", "sweets", [('1.0 tbsp', "1 tablespoon", "ملعقة كبيرة")]),
    "sugar": ("Sugar", "سكر", "sweets", [('1.0 tsp', "1 teaspoon", "ملعقة صغيرة"), ('1.0 serving 1 cube', "1 cube", "مكعب واحد")]),
    "almonds": ("Almonds", "لوز", "protein", [('1.0 oz', "1 handful (23 almonds)", "حفنة (23 حبة)")]),
}

def nutrients(v):
    p = v["per100g"]
    g = lambda k: p.get(k, -1)
    return {"carbsPer100g": p["carbs"], "fibrePer100g": g("fibre"), "sugarPer100g": g("sugar"),
            "proteinPer100g": g("protein"), "fatPer100g": g("fat"), "kcalPer100g": g("kcal")}

items = []
for key, (en, ar, cat, picks) in FOODS.items():
    v = raw[key]
    portions = []
    for prefix, pen, par in picks:
        match = next((p for p in v["portions"] if (str(p["label"]) + "=" + str(p["grams"])).startswith(prefix) or str(p["label"]).startswith(prefix)), None)
        if match is None:
            raise SystemExit(f"{key}: no FDC portion '{prefix}' in {[p['label'] for p in v['portions']]}")
        portions.append({"labelEn": pen, "labelAr": par, "grams": match["grams"]})
    portions.append({"labelEn": "100 g", "labelAr": "100 غ", "grams": 100})
    item = {"id": key, "nameEn": en, "nameAr": ar, "category": cat}
    item.update(nutrients(v))
    item.update({"portions": portions, "source": "USDA FoodData Central", "sourceId": str(v["fdcId"]),
                 "sourceDescription": v["description"], "reviewed": True, "note": "", "photo": ""})
    items.append(item)

# Tea with sugar: no matching FDC record, so it is calculated from two FDC records (1 cup black tea + 2 tsp sugar).
tea, sugar = raw["tea_black"], raw["sugar"]
tea_g = next(p["grams"] for p in tea["portions"] if p["label"] == "1 cup")
tsp_g = next(p["grams"] for p in sugar["portions"] if str(p["label"]).startswith("1.0 tsp"))
total = tea_g + 2 * tsp_g
mix = {k: round((tea_g * tea["per100g"][k] + 2 * tsp_g * sugar["per100g"][k]) / total, 2) for k in ("carbs", "fibre", "sugar", "protein", "fat", "kcal")}
items.append({"id": "tea_sugar", "nameEn": "Tea with sugar (2 tsp per cup)", "nameAr": "شاي بالسكر (ملعقتان صغيرتان للكوب)",
    "category": "drinks", "carbsPer100g": mix["carbs"], "fibrePer100g": mix["fibre"], "sugarPer100g": mix["sugar"],
    "proteinPer100g": mix["protein"], "fatPer100g": mix["fat"], "kcalPer100g": mix["kcal"],
    "portions": [{"labelEn": "1 cup", "labelAr": "كوب واحد", "grams": round(total, 1)}, {"labelEn": "100 g", "labelAr": "100 غ", "grams": 100}],
    "source": "USDA FoodData Central, calculated", "sourceId": f"{tea['fdcId']}+{sugar['fdcId']}",
    "sourceDescription": f"Calculated: 1 cup {tea['description']} ({tea_g} g) + 2 tsp {raw['sugar']['description']} ({2 * tsp_g} g)",
    "reviewed": False, "note": "Recipe estimate; sugar per cup varies.", "photo": ""})

# Labneh: not in FDC; strained yogurt is close to whole-milk Greek yogurt, so that record is used as a stand-in.
gy = raw["greek_yogurt"]
lab = {"id": "labneh", "nameEn": "Labneh", "nameAr": "لبنة", "category": "dairy"}
lab.update(nutrients(gy))
lab.update({"portions": [{"labelEn": "100 g", "labelAr": "100 غ", "grams": 100}], "source": "USDA FoodData Central, stand-in",
    "sourceId": str(gy["fdcId"]), "sourceDescription": gy["description"] + " (used as a stand-in for labneh)",
    "reviewed": False, "note": "No labneh entry in FDC; values from whole-milk Greek yogurt.", "photo": ""})
items.append(lab)

data = {"version": 1, "generated": datetime.date.today().isoformat(),
        "source": "USDA, Agricultural Research Service. FoodData Central. fdc.nal.usda.gov (public domain, CC0). SR Legacy and FNDDS records.",
        "items": items}
os.makedirs(os.path.dirname(OUT), exist_ok=True)
json.dump(data, open(OUT, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print(len(items), "items ->", OUT)
print("tea_sugar per100", mix, "portion", total)
