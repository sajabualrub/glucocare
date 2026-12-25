# GlucoCare food dataset (bundled, read-only)

`Assets/GlucoCare/Data/foods.json` is generated from USDA FoodData Central (public domain, CC0).

- `fdc_fetch.py` looks up each food on fdc.nal.usda.gov (public website data endpoints, no API key) and saves the
  chosen record's per-100 g nutrients and household portions to `fdc_raw.json`.
- `build_foods.py` turns `fdc_raw.json` into `foods.json`: English/Arabic names, category, chosen FDC portions
  (+ 100 g) and the FDC id (`sourceId`) for every item.
- Every value is copied from the cited FDC record. Two items are marked `reviewed: false`:
  - `tea_sugar`: calculated from FDC 2710488 (black tea) + 169655 (sugar), 1 cup + 2 tsp.
  - `labneh`: no FDC entry; uses FDC 171304 (Greek yogurt, plain, whole milk) as a stand-in.
- Regional-name mapping to review: "Arabic bread" = FDC pita; "Ful medames" = plain boiled fava beans (no oil);
  hummus = US commercial hummus. A dietitian should review names, portions and mappings before release.
