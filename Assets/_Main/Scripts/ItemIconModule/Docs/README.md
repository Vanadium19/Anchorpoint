# ItemIconModule

Editor-only tool for rendering item icons from prefabs into transparent PNG sprites and assigning them to `ItemDataSo`.

## Открытие

`Tools → Item Icon Studio`

## Пайплайн

1. Выбери префаб предмета (asset, не объект сцены).
2. Инструмент попытается найти `ItemDataSo`, чей `worldPrefab` ссылается на этот префаб.
3. Модель появится в preview-области:
   - ЛКМ + перетаскивание — вращение;
   - колесо — зум;
   - `Reset Rotation` — исходная ориентация префаба;
   - `Auto Frame` — сброс зума;
   - пресеты вращения: Front/Back/Left/Right, Top/Bottom, Iso 45/135/225/315, Roll 0/90, шаги ±15° по Yaw/Pitch.
4. Укажи размеры `Width`/`Height` (для связанного `ItemDataSo` они сохраняются в ассет).
5. Настрой рендер и нажми `Render & Save`.

## Настройки

- **Cell Pixels** — базовый размер ячейки (итог: `Width * CellPixels × Height * CellPixels`, максимум 2048).
- **Super Sampling** — SSAA 1x/2x/4x (единственный пост-эффект).
- **Orthographic** — ортокамера или перспектива.
- **Light Preset** — Studio / Soft / Flat.
- **Output** — путь сохранения; для связанного предмета это папка `ItemDataSo`, имя `<Name>_Icon.png`.
- **Auto Assign Icon** — записать спрайт в `ItemDataSo.icon`.
- **Overwrite Existing** — перезаписывать существующий PNG.

## Сохранение

- PNG пишется рядом с `ItemDataSo` (или в выбранную папку внутри `Assets`).
- Импорт: Sprite (Single), `alphaIsTransparency`, без мипмапов, Bilinear, Clamp, без сжатия.
- Для связанного предмета спрайт автоматически присваивается в `ItemDataSo.icon` (с поддержкой Undo).

## Ограничения текущей версии

- Только Editor: модуль не попадает в билд.
- Нет батч-генерации.
- Превью в инвентаре — мок-сетка на основе `GridStyleSo` и `ItemRaritySo` (без реального `Item.prefab`).
- Из постобработки — только SSAA.
