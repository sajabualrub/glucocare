"""Look up USDA FoodData Central entries for the GlucoCare seed foods (public domain data).
Uses the public FDC website data endpoints (no API key). Writes fdc_raw.json for review."""
import json, re, time, urllib.request, sys

BASE = "https://fdc.nal.usda.gov/portal-data/external"
OUT = sys.argv[1]

# (key, query, data types, regex the chosen description must match)
FOODS = [
    ("pita_white", "pita white enriched", ["SR Legacy"], r"^Bread, pita, white"),
    ("pita_wholewheat", "pita whole-wheat", ["SR Legacy"], r"^Bread, pita, whole-wheat"),
    ("bread_white", "bread white commercially prepared", ["SR Legacy"], r"^Bread, white, commercially prepared \(includes soft bread crumbs\)$"),
    ("rice_white", "rice white long-grain regular enriched cooked", ["SR Legacy"], r"^Rice, white, long-grain, regular, enriched, cooked$"),
    ("rice_brown", "rice brown long-grain cooked", ["SR Legacy"], r"^Rice, brown, long-grain, cooked"),
    ("bulgur", "bulgur cooked", ["SR Legacy"], r"^Bulgur, cooked"),
    ("pasta", "pasta cooked enriched without added salt", ["SR Legacy"], r"^Pasta, cooked, enriched, without added salt$"),
    ("oats", "oats regular quick unenriched cooked with water without salt", ["SR Legacy"], r"^Cereals, oats, regular and quick, unenriched, cooked with water"),
    ("potato", "potatoes boiled cooked without skin flesh without salt", ["SR Legacy"], r"^Potatoes, boiled, cooked without skin, flesh, without salt"),
    ("cornflakes", "cereals ready-to-eat corn flakes", ["SR Legacy"], r"CORN FLAKES|Corn Flakes|corn flakes"),
    ("hummus", "hummus commercial", ["SR Legacy"], r"^Hummus, commercial"),
    ("falafel", "falafel home-prepared", ["SR Legacy"], r"^Falafel"),
    ("ful", "broadbeans fava beans mature seeds cooked boiled without salt", ["SR Legacy"], r"^Broadbeans \(fava beans\), mature seeds, cooked, boiled, without salt"),
    ("lentil_soup", "soup lentil", ["Survey (FNDDS)"], r"^Soup, lentil$"),
    ("tabbouleh", "tabbouleh", ["Survey (FNDDS)", "SR Legacy"], r"[Tt]abbouleh|[Tt]abouli"),
    ("chickpeas", "chickpeas garbanzo mature seeds cooked boiled without salt", ["SR Legacy"], r"^Chickpeas \(garbanzo beans, bengal gram\), mature seeds, cooked, boiled, without salt"),
    ("lentils", "lentils mature seeds cooked boiled without salt", ["SR Legacy"], r"^Lentils, mature seeds, cooked, boiled, without salt"),
    ("milk_whole", "milk whole 3.25% milkfat with added vitamin D", ["SR Legacy"], r"^Milk, whole, 3\.25% milkfat, with added vitamin D"),
    ("milk_lowfat", "milk lowfat fluid 1% milkfat with added vitamin A and vitamin D", ["SR Legacy"], r"^Milk, lowfat, fluid, 1% milkfat, with added vitamin A and vitamin D"),
    ("yogurt", "yogurt plain whole milk", ["SR Legacy"], r"^Yogurt, plain, whole milk"),
    ("greek_yogurt", "yogurt greek plain whole milk", ["SR Legacy"], r"^Yogurt, Greek, plain, whole milk"),
    ("feta", "cheese feta", ["SR Legacy"], r"^Cheese, feta$"),
    ("egg", "egg whole cooked hard-boiled", ["SR Legacy"], r"^Egg, whole, cooked, hard-boiled"),
    ("chicken", "chicken broilers or fryers breast meat only cooked roasted", ["SR Legacy"], r"^Chicken, broilers or fryers, breast, meat only, cooked, roasted"),
    ("fish", "fish tilapia cooked dry heat", ["SR Legacy"], r"^Fish, tilapia, cooked, dry heat"),
    ("tuna", "fish tuna light canned in water drained solids", ["SR Legacy"], r"^Fish, tuna, light, canned in water, drained solids"),
    ("apple", "apples raw with skin", ["SR Legacy"], r"^Apples, raw, with skin"),
    ("banana", "bananas raw", ["SR Legacy"], r"^Bananas, raw$"),
    ("orange", "oranges raw all commercial varieties", ["SR Legacy"], r"^Oranges, raw, all commercial varieties"),
    ("dates_medjool", "dates medjool", ["SR Legacy"], r"^Dates, medjool"),
    ("dates_deglet", "dates deglet noor", ["SR Legacy"], r"^Dates, deglet noor"),
    ("grapes", "grapes red or green raw", ["SR Legacy"], r"^Grapes, red or green"),
    ("watermelon", "watermelon raw", ["SR Legacy"], r"^Watermelon, raw"),
    ("tomato", "tomatoes red ripe raw year round average", ["SR Legacy"], r"^Tomatoes, red, ripe, raw, year round average"),
    ("cucumber", "cucumber with peel raw", ["SR Legacy"], r"^Cucumber, with peel, raw"),
    ("carrot", "carrots raw", ["SR Legacy"], r"^Carrots, raw$"),
    ("lettuce", "lettuce cos or romaine raw", ["SR Legacy"], r"^Lettuce, cos or romaine, raw"),
    ("orange_juice", "orange juice raw", ["SR Legacy"], r"^Orange juice, raw"),
    ("tea_sugar", "tea presweetened with sugar", ["Survey (FNDDS)"], r"^Tea, .*(presweetened|sweetened) with sugar"),
    ("cola", "beverages carbonated cola regular", ["SR Legacy"], r"^Beverages, carbonated, cola, (regular|contains caffeine)"),
    ("baklava", "baklava", ["Survey (FNDDS)", "SR Legacy"], r"^Baklava"),
    ("honey", "honey", ["SR Legacy"], r"^Honey$"),
    ("sugar", "sugars granulated", ["SR Legacy"], r"^Sugars, granulated$"),
    ("almonds", "nuts almonds", ["SR Legacy"], r"^Nuts, almonds$"),
    ("olives", "olives ripe canned small-extra large", ["SR Legacy"], r"^Olives, ripe, canned \(small-extra large\)"),
]

NUTRIENTS = {"carbs": ("1005", "205"), "fibre": ("1079", "291"), "sugar": ("2000", "269"),
             "protein": ("1003", "203"), "fat": ("1004", "204"), "kcal": ("1008", "208")}

def get(url, body=None):
    for attempt in range(3):
        try:
            req = urllib.request.Request(url, data=json.dumps(body).encode() if body else None,
                                         headers={"Content-Type": "application/json", "User-Agent": "GlucoCare-dataset-build"})
            with urllib.request.urlopen(req, timeout=30) as r:
                return json.load(r)
        except Exception as e:
            time.sleep(2 + attempt * 2)
            err = e
    raise err

out = {}
for key, query, types, pattern in FOODS:
    res = get(BASE + "/search", {"generalSearchInput": query, "dataType": types, "pageSize": 25})
    pick = next((f for f in res.get("foods", []) if re.search(pattern, f["description"])), None)
    if not pick:
        out[key] = {"error": "no match", "candidates": [f["description"] for f in res.get("foods", [])[:8]]}
        print(key, "NO MATCH", out[key]["candidates"][:4]); time.sleep(0.6); continue
    d = get(f"{BASE}/{pick['fdcId']}")
    vals = {}
    for fn in d.get("foodNutrients", []):
        n = fn.get("nutrient", {})
        num = str(n.get("number", ""))
        v = fn.get("value", fn.get("amount"))
        if v is None: continue
        for k, (nid, nnum) in NUTRIENTS.items():
            if (str(n.get("id")) == nid or num == nnum) and k not in vals:
                vals[k] = v
    portions = []
    for p in d.get("foodMeasures", []) + d.get("foodPortions", []):
        if p.get("disseminationText"):
            label = p["disseminationText"]
        else:
            unit = (p.get("measureUnit") or {}).get("name")
            parts = [str(p.get("value", p.get("amount", ""))), unit if unit and unit != "undetermined" else "", p.get("modifier") or ""]
            label = " ".join(x for x in parts if x).strip()
        portions.append({"label": label, "grams": p.get("gramWeight")})
    out[key] = {"fdcId": pick["fdcId"], "dataType": pick.get("dataType"), "description": d.get("description"),
                "per100g": vals, "portions": portions}
    print(key, pick["fdcId"], d.get("description"), vals)
    time.sleep(0.6)

json.dump(out, open(OUT, "w", encoding="utf-8"), indent=1, ensure_ascii=False)
print("saved", OUT)
