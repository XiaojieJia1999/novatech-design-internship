from pathlib import Path
import math

from PIL import Image, ImageDraw, ImageFont


ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "Assets/Resources/Training/TeachingScreens/level5/bigdata/visuals"
W, H = 1600, 800
FONT = Path(r"C:\Windows\Fonts\segoeui.ttf")
BOLD = Path(r"C:\Windows\Fonts\segoeuib.ttf")

BG = "#071423"
PANEL = "#132334"
PANEL_2 = "#1a2d40"
GRID = "#526b80"
WHITE = "#f4f8fb"
TEXT = "#cfe3ef"
MUTED = "#8eb1c4"
BLUE = "#3e78cf"
CYAN = "#29b8dc"
PURPLE = "#8264cf"
ORANGE = "#f08a24"
GREEN = "#37b879"
RED = "#e65358"
YELLOW = "#f0c53d"


def f(size, bold=False):
    return ImageFont.truetype(str(BOLD if bold else FONT), size=size)


def bbox_size(draw, value, used_font):
    box = draw.textbbox((0, 0), value, font=used_font)
    return box[2] - box[0], box[3] - box[1]


def wrap_lines(draw, value, used_font, width):
    lines = []
    for paragraph in value.split("\n"):
        if not paragraph:
            lines.append("")
            continue
        words = paragraph.split(" ")
        current = words[0]
        for word in words[1:]:
            candidate = current + " " + word
            if bbox_size(draw, candidate, used_font)[0] <= width:
                current = candidate
            else:
                lines.append(current)
                current = word
        lines.append(current)
    return lines


def text_fit(draw, value, box, size=24, min_size=14, fill=TEXT, bold=False, align="left", spacing=5):
    x1, y1, x2, y2 = box
    selected = None
    lines = None
    for current_size in range(size, min_size - 1, -1):
        used_font = f(current_size, bold)
        candidate = wrap_lines(draw, value, used_font, x2 - x1)
        line_height = bbox_size(draw, "Ag", used_font)[1] + spacing
        if line_height * len(candidate) <= y2 - y1:
            selected, lines = used_font, candidate
            break
    if selected is None:
        selected = f(min_size, bold)
        lines = wrap_lines(draw, value, selected, x2 - x1)
    line_height = bbox_size(draw, "Ag", selected)[1] + spacing
    total_height = line_height * len(lines)
    y = y1 + max(0, (y2 - y1 - total_height) / 2)
    for line in lines:
        line_width = bbox_size(draw, line, selected)[0]
        if align == "center":
            x = x1 + (x2 - x1 - line_width) / 2
        elif align == "right":
            x = x2 - line_width
        else:
            x = x1
        draw.text((x, y), line, font=selected, fill=fill)
        y += line_height


def canvas():
    image = Image.new("RGB", (W, H), BG)
    return image, ImageDraw.Draw(image)


def banner(draw, value):
    draw.rounded_rectangle((20, 15, W - 20, 65), radius=12, fill="#0b2636", outline=CYAN, width=2)
    text_fit(draw, value, (40, 20, W - 40, 60), 25, 20, "#9fe7f5", True, "center")


def panel(draw, box, title, accent):
    x1, y1, x2, y2 = box
    draw.rounded_rectangle(box, radius=16, fill=PANEL, outline=GRID, width=2)
    draw.rectangle((x1, y1, x1 + 9, y2), fill=accent)
    draw.rectangle((x1 + 10, y1 + 1, x2 - 1, y1 + 52), fill=PANEL_2)
    text_fit(draw, title, (x1 + 24, y1 + 5, x2 - 12, y1 + 48), 27, 19, WHITE, True)
    return x1 + 20, y1 + 62, x2 - 16, y2 - 16


def arrow(draw, start, end, color=CYAN, width=8):
    draw.line((start, end), fill=color, width=width)
    angle = math.atan2(end[1] - start[1], end[0] - start[0])
    length = 20
    spread = 0.58
    points = [
        end,
        (end[0] - length * math.cos(angle - spread), end[1] - length * math.sin(angle - spread)),
        (end[0] - length * math.cos(angle + spread), end[1] - length * math.sin(angle + spread)),
    ]
    draw.polygon(points, fill=color)


def poly_arrow(draw, points, color=CYAN, width=7):
    draw.line(points, fill=color, width=width, joint="curve")
    arrow(draw, points[-2], points[-1], color, width)


def chip(draw, box, value, color, size=21):
    draw.rounded_rectangle(box, radius=10, fill="#0d1e2c", outline=color, width=2)
    text_fit(draw, value, (box[0] + 8, box[1] + 4, box[2] - 8, box[3] - 4), size, 13, WHITE, True, "center")


def table(draw, box, headers, rows, widths=None, font_size=20):
    x1, y1, x2, y2 = box
    cols = len(headers)
    widths = widths or [1 / cols] * cols
    total = sum(widths)
    widths = [(x2 - x1) * value / total for value in widths]
    row_height = (y2 - y1) / (len(rows) + 1)
    x = x1
    for index, header in enumerate(headers):
        nx = x + widths[index]
        draw.rectangle((x, y1, nx, y1 + row_height), fill="#22445a", outline=GRID, width=1)
        text_fit(draw, header, (x + 5, y1 + 3, nx - 5, y1 + row_height - 3), font_size, 13, WHITE, True, "center")
        x = nx
    for row_index, row in enumerate(rows):
        top = y1 + (row_index + 1) * row_height
        x = x1
        for col_index, value in enumerate(row):
            nx = x + widths[col_index]
            draw.rectangle((x, top, nx, top + row_height), fill="#112332", outline=GRID, width=1)
            text_fit(draw, str(value), (x + 5, top + 3, nx - 5, top + row_height - 3), font_size, 12, TEXT, False, "center")
            x = nx


def save(image, name):
    OUT.mkdir(parents=True, exist_ok=True)
    path = OUT / f"{name}.png"
    image.save(path, optimize=True)
    print(path)


def mapreduce():
    image, draw = canvas()
    banner(draw, "Concrete example: distributed word count")
    boxes = [(20, 90, 300, 755), (330, 90, 625, 755), (655, 90, 950, 755), (980, 90, 1260, 755), (1290, 90, 1580, 755)]
    contents = [panel(draw, boxes[i], title, color) for i, (title, color) in enumerate([
        ("1  Input partitions", BLUE), ("2  Map locally", CYAN), ("3  Shuffle by key", PURPLE), ("4  Reduce", ORANGE), ("5  Output", GREEN)])]
    table(draw, contents[0], ["Partition", "Records"], [["P1", "motor hot"], ["P2", "motor stopped"], ["P3", "pump hot"]], [0.34, 0.66], 20)
    text_fit(draw, "P1 → (motor,1) (hot,1)\n\nP2 → (motor,1) (stopped,1)\n\nP3 → (pump,1) (hot,1)", contents[1], 22, 15, TEXT)
    table(draw, contents[2], ["Key", "Grouped values"], [["motor", "[1, 1]"], ["hot", "[1, 1]"], ["stopped", "[1]"], ["pump", "[1]"]], [0.42, 0.58], 18)
    text_fit(draw, "motor: 1 + 1 = 2\n\nhot: 1 + 1 = 2\n\nstopped: 1\n\npump: 1", contents[3], 22, 16, TEXT)
    table(draw, contents[4], ["Word", "Count"], [["motor", "2"], ["hot", "2"], ["stopped", "1"], ["pump", "1"]], [0.65, 0.35], 20)
    for i in range(4):
        arrow(draw, (boxes[i][2] + 4, 420), (boxes[i + 1][0] - 4, 420))
    save(image, "bigdata_mapreduce_flow")


def spark():
    image, draw = canvas()
    banner(draw, "Concrete example: reuse prepared partitions during iterative model training")
    boxes = [(25, 105, 285, 700), (320, 105, 585, 700), (620, 105, 925, 700), (965, 105, 1280, 700), (1320, 105, 1575, 700)]
    labels = [("1  Persistent store", BLUE), ("2  Prepare once", CYAN), ("3  Cache", PURPLE), ("4  Repeated passes", ORANGE), ("5  Result", GREEN)]
    c = [panel(draw, boxes[i], *labels[i]) for i in range(5)]
    table(draw, c[0], ["HDFS block", "Rows"], [["B1", "1–500k"], ["B2", "500k–1m"], ["B3", "1m–1.5m"]], [0.48, 0.52], 18)
    text_fit(draw, "Parse timestamps\n→ filter invalid rows\n→ standardize units\n→ build feature columns", c[1], 24, 16)
    table(draw, c[2], ["Cached partition", "State"], [["A", "READY"], ["B", "READY"], ["C", "READY"]], [0.64, 0.36], 18)
    table(draw, c[3], ["Pass", "Action", "Loss"], [["1", "train", "0.42"], ["2", "score + adjust", "0.25"], ["3", "score + adjust", "0.18"]], [0.18, 0.55, 0.27], 16)
    text_fit(draw, "Model v3\nloss = 0.18\n\nWrite model + metrics to persistent storage.", c[4], 24, 16, TEXT, True, "center")
    for i in range(4):
        arrow(draw, (boxes[i][2] + 4, 400), (boxes[i + 1][0] - 4, 400))
    poly_arrow(draw, [(1200, 710), (1200, 755), (775, 755), (775, 705)], YELLOW, 6)
    text_fit(draw, "next pass reuses cached features", (800, 720, 1180, 755), 18, 14, YELLOW, True, "center")
    save(image, "bigdata_spark_iteration")


def quality():
    image, draw = canvas()
    banner(draw, "Concrete example: clean sensor records with documented, auditable rules")
    boxes = [(25, 95, 405, 755), (435, 95, 780, 755), (810, 95, 1165, 755), (1195, 95, 1575, 755)]
    c = [panel(draw, boxes[i], title, color) for i, (title, color) in enumerate([
        ("1  Raw records", BLUE), ("2  Detected issues", RED), ("3  Documented actions", ORANGE), ("4  Canonical output", GREEN)])]
    table(draw, c[0], ["id", "time", "temp", "vibration"], [["R-17", "08:05", "180 C", "missing"], ["R-17", "08:05", "356 F", "missing"]], [0.22, 0.24, 0.26, 0.28], 16)
    text_fit(draw, "• duplicate key: (machine_id, time)\n\n• mixed units: C and F\n\n• missing vibration value", c[1], 23, 16)
    text_fit(draw, "1. Keep one duplicate using source priority.\n\n2. Convert 356 F → 180 C.\n\n3. Do not invent vibration; preserve a missing flag.", c[2], 22, 15)
    table(draw, (c[3][0], c[3][1], c[3][2], 450), ["id", "time", "temp", "vibration"], [["R-17", "08:05", "180 C", "missing"]], [0.22, 0.24, 0.26, 0.28], 16)
    chip(draw, (c[3][0], 485, c[3][2], 705),
         "QUALITY FLAGS\n\nduplicate_resolved = true\nvibration_missing = true",
         GREEN, 19)
    for i in range(3):
        arrow(draw, (boxes[i][2] + 4, 420), (boxes[i + 1][0] - 4, 420))
    save(image, "bigdata_pipeline_quality")


def pipeline_modeling():
    image, draw = canvas()
    banner(draw, "Split before fitting: learned transformations must never see the sealed test records")
    panel(draw, (25, 240, 270, 560), "1  Validated data", BLUE)
    text_fit(draw, "1,000 raw records\nvalidated schema + units", (50, 340, 245, 500), 24, 17, TEXT, True, "center")
    split = panel(draw, (320, 105, 575, 700), "2  Split first", PURPLE)
    chip(draw, (350, 230, 545, 330), "800 train + validation", CYAN, 20)
    chip(draw, (350, 475, 545, 575), "200 sealed test", PURPLE, 20)
    transform = panel(draw, (625, 85, 900, 360), "3  Fit transforms", CYAN)
    text_fit(draw, "Learn imputer, scaler, and feature rules from the 800 training rows only.", transform, 22, 15)
    train = panel(draw, (950, 85, 1225, 360), "4  Train + tune", ORANGE)
    text_fit(draw, "Cross-validation compares choices inside the training branch.", train, 22, 15)
    final = panel(draw, (1280, 240, 1575, 560), "5  Final test once", GREEN)
    text_fit(draw, "Lock model v7\n+\napply saved transforms to 200 untouched rows\n=\none final estimate", final, 21, 14, TEXT, True, "center")
    arrow(draw, (270, 400), (320, 400))
    poly_arrow(draw, [(575, 275), (600, 275), (625, 220)], CYAN)
    arrow(draw, (900, 220), (950, 220), CYAN)
    poly_arrow(draw, [(1225, 220), (1260, 220), (1280, 335)], GREEN)
    poly_arrow(draw, [(575, 525), (1130, 525), (1130, 600), (1410, 600), (1410, 560)], PURPLE)
    chip(draw, (720, 500, 1080, 565), "SEALED TEST BYPASSES FITTING", PURPLE, 17)
    save(image, "bigdata_pipeline_modeling")


def deploy_monitor():
    image, draw = canvas()
    banner(draw, "A deployed model remains valid only while monitored evidence stays within requirements")
    boxes = [(30, 115, 325, 690), (365, 115, 655, 690), (695, 115, 1000, 690), (1040, 115, 1380, 690)]
    c = [panel(draw, boxes[i], title, color) for i, (title, color) in enumerate([
        ("1  Held-out evaluation", GREEN), ("2  Deploy model v1", CYAN), ("3  Monitor live evidence", ORANGE), ("4  Review decision", RED)])]
    table(draw, c[0], ["Metric", "Required", "Observed"], [["Recall", ">= 90%", "92%"], ["FPR", "<= 5%", "4%"], ["Latency", "<= 2 s", "1.3 s"]], [0.36, 0.32, 0.32], 16)
    text_fit(draw, "Prediction service\n→ maintenance alert\n→ recorded action and outcome", c[1], 22, 15, TEXT, True, "center")
    table(draw, c[2], ["Signal", "Threshold", "Live"], [["Drift", "< 0.20", "0.31"], ["Recall", ">= 90%", "84%"], ["p95 latency", "<= 2 s", "1.5 s"]], [0.40, 0.32, 0.28], 15)
    text_fit(draw, "Drift and recall fail.\n\nPause or constrain use.\nInvestigate data.\nRetrain and re-evaluate before release.", c[3], 21, 14)
    for i in range(3):
        arrow(draw, (boxes[i][2] + 5, 405), (boxes[i + 1][0] - 5, 405))
    poly_arrow(draw, [(1210, 705), (1210, 755), (180, 755), (180, 695)], PURPLE, 6)
    text_fit(draw, "failed evidence returns to evaluation; it does not silently continue", (430, 720, 970, 758), 17, 13, "#d8c3ff", True, "center")
    save(image, "bigdata_pipeline_deploy_monitor")


def classification():
    image, draw = canvas()
    banner(draw, "Classification training uses known labels; inference predicts one of those known categories")
    train_box = (25, 90, 1575, 395)
    infer_box = (25, 425, 1575, 755)
    draw.rounded_rectangle(train_box, radius=16, fill=PANEL, outline=ORANGE, width=2)
    draw.rounded_rectangle(infer_box, radius=16, fill=PANEL, outline=GREEN, width=2)
    text_fit(draw, "TRAINING", (45, 105, 190, 145), 25, 18, ORANGE, True)
    table(draw, (55, 160, 520, 355), ["vibration", "temp", "known label"], [["2.1", "54 C", "Normal"], ["8.5", "91 C", "Failure"], ["7.8", "86 C", "Failure"]], [0.31, 0.27, 0.42], 17)
    chip(draw, (650, 175, 930, 335), "LEARN\nfeature → label boundary", PURPLE, 22)
    text_fit(draw, "The model is allowed to use the known labels here.", (1010, 185, 1515, 325), 23, 16, TEXT, True, "center")
    arrow(draw, (525, 255), (645, 255), ORANGE)
    arrow(draw, (935, 255), (1000, 255), ORANGE)
    text_fit(draw, "INFERENCE", (45, 440, 210, 480), 25, 18, GREEN, True)
    table(draw, (65, 510, 440, 690), ["new vibration", "new temp"], [["8.2", "89 C"]], [0.5, 0.5], 18)
    chip(draw, (560, 510, 860, 690), "LOCKED MODEL\n(no new label supplied)", PURPLE, 20)
    chip(draw, (995, 505, 1270, 690), "P(Failure) = 0.82", ORANGE, 23)
    chip(draw, (1330, 505, 1530, 690), "threshold 0.50\n→ Failure", GREEN, 21)
    arrow(draw, (445, 600), (555, 600), CYAN)
    arrow(draw, (865, 600), (990, 600), CYAN)
    arrow(draw, (1275, 600), (1325, 600), GREEN)
    save(image, "bigdata_task_classification")


def forest():
    image, draw = canvas()
    banner(draw, "Random Forest regression: the same new record passes through varied trees; numeric outputs are averaged")
    input_box = panel(draw, (25, 245, 300, 570), "1  New record", BLUE)
    text_fit(draw, "speed = 120 rpm\ntemp = 82 C\npressure = 4.1 bar", input_box, 22, 15, TEXT, True, "center")
    tree_boxes = [(390, 90, 805, 285), (390, 305, 805, 500), (390, 520, 805, 715)]
    specs = [
        ("2A  Tree A", CYAN, "bootstrap rows A\nfeatures: speed + temp\nprediction = 498 g"),
        ("2B  Tree B", GREEN, "bootstrap rows B\nfeatures: temp + pressure\nprediction = 505 g"),
        ("2C  Tree C", ORANGE, "bootstrap rows C\nfeatures: speed + pressure\nprediction = 502 g"),
    ]
    for box, spec in zip(tree_boxes, specs):
        content = panel(draw, box, spec[0], spec[1])
        text_fit(draw, spec[2], content, 20, 14, TEXT, False, "center")
        arrow(draw, (300, 405), (box[0] - 5, (box[1] + box[3]) / 2), spec[1], 6)
    avg = panel(draw, (900, 180, 1255, 620), "3  Arithmetic mean", PURPLE)
    text_fit(draw, "(498 + 505 + 502) / 3\n\n= 501.7 g", avg, 30, 20, WHITE, True, "center")
    result = panel(draw, (1320, 245, 1575, 570), "4  Final prediction", GREEN)
    text_fit(draw, "packet weight\n501.7 g", result, 27, 18, "#a9f2cd", True, "center")
    for box, spec in zip(tree_boxes, specs):
        arrow(draw, (box[2] + 5, (box[1] + box[3]) / 2), (895, 400), spec[1], 6)
    arrow(draw, (1255, 400), (1315, 400), GREEN)
    save(image, "bigdata_regression_forest")


def xgboost():
    image, draw = canvas()
    banner(draw, "XGBoost regression: each new tree corrects what the current ensemble still gets wrong")
    stages = [
        ("1  Initial", BLUE, "prediction\n480 g\nresidual = +20 g"),
        ("2  Tree 1", RED, "learn correction\n+12 g\nnew prediction 492 g"),
        ("3  Tree 2", ORANGE, "remaining residual +8 g\ncorrection +5 g\nnew prediction 497 g"),
        ("4  Tree 3", PURPLE, "remaining residual +3 g\ncorrection +2 g\nnew prediction 499 g"),
        ("5  Ensemble", GREEN, "sum of sequential corrections\nfinal prediction = 499 g"),
    ]
    boxes = []
    width = 290
    for i, stage in enumerate(stages):
        x1 = 20 + i * 316
        box = (x1, 115, x1 + width, 700)
        boxes.append(box)
        content = panel(draw, box, stage[0], stage[1])
        text_fit(draw, stage[2], (content[0], 200, content[2], 390), 22, 15, TEXT, True, "center")
        bar_y = 525
        residuals = [20, 8, 3, 1, 1]
        draw.rectangle((content[0], bar_y, content[2], bar_y + 34), fill="#0b1c29", outline=GRID, width=1)
        fill_width = (content[2] - content[0]) * residuals[i] / 20
        draw.rectangle((content[0], bar_y, content[0] + fill_width, bar_y + 34), fill=stage[1])
        text_fit(draw, f"remaining error: {residuals[i]} g", (content[0], 580, content[2], 640), 18, 13, MUTED, True, "center")
        if i < 4:
            arrow(draw, (box[2] + 3, 410), (box[2] + 23, 410), CYAN, 6)
    save(image, "bigdata_regression_xgboost")


def scatter(draw, box, points, centroids, assignment=None, trails=None):
    x1, y1, x2, y2 = box
    draw.rectangle(box, fill="#081823", outline=GRID, width=2)
    colors = [CYAN, PURPLE, ORANGE]
    for index, point in enumerate(points):
        color = MUTED if assignment is None else colors[assignment[index]]
        px = x1 + 25 + point[0] * (x2 - x1 - 50)
        py = y2 - 25 - point[1] * (y2 - y1 - 50)
        draw.ellipse((px - 6, py - 6, px + 6, py + 6), fill=color)
    if trails:
        for old, new, color in trails:
            ox = x1 + 25 + old[0] * (x2 - x1 - 50)
            oy = y2 - 25 - old[1] * (y2 - y1 - 50)
            nx = x1 + 25 + new[0] * (x2 - x1 - 50)
            ny = y2 - 25 - new[1] * (y2 - y1 - 50)
            arrow(draw, (ox, oy), (nx, ny), color, 4)
    for index, centroid in enumerate(centroids):
        cx = x1 + 25 + centroid[0] * (x2 - x1 - 50)
        cy = y2 - 25 - centroid[1] * (y2 - y1 - 50)
        draw.ellipse((cx - 13, cy - 13, cx + 13, cy + 13), fill=colors[index], outline=WHITE, width=3)


def kmeans():
    image, draw = canvas()
    banner(draw, "K-Means alternates assignment and centroid update until the centers stop moving")
    points = [(0.10,0.15),(0.16,0.22),(0.22,0.12),(0.18,0.30),(0.27,0.25),(0.72,0.70),(0.78,0.82),(0.84,0.73),(0.68,0.83),(0.88,0.87),(0.58,0.20),(0.65,0.28),(0.72,0.18),(0.78,0.30)]
    assignment = [0,0,0,0,0,1,1,1,1,1,2,2,2,2]
    old = [(0.20,0.65),(0.56,0.67),(0.50,0.38)]
    new = [(0.19,0.21),(0.78,0.79),(0.68,0.24)]
    boxes = [(55, 125, 750, 375), (850, 125, 1545, 375), (850, 485, 1545, 735), (55, 485, 750, 735)]
    titles = [("1  Choose K = 3", BLUE), ("2  Assign nearest centroid", CYAN), ("3  Update to assigned mean", ORANGE), ("4  Repeat until movement < tolerance", GREEN)]
    for box, item in zip(boxes, titles):
        draw.rounded_rectangle(box, radius=14, fill=PANEL, outline=item[1], width=3)
        text_fit(draw, item[0], (box[0] + 15, box[1] + 8, box[2] - 15, box[1] + 45), 21, 15, WHITE, True, "center")
    scatter(draw, (80, 175, 725, 350), points, old)
    scatter(draw, (875, 175, 1520, 350), points, old, assignment)
    scatter(draw, (875, 535, 1520, 710), points, new, assignment, [(old[i], new[i], [CYAN,PURPLE,ORANGE][i]) for i in range(3)])
    scatter(draw, (80, 535, 725, 710), points, new, assignment)
    arrow(draw, (750, 250), (845, 250), CYAN)
    arrow(draw, (1195, 380), (1195, 480), CYAN)
    arrow(draw, (850, 610), (755, 610), CYAN)
    arrow(draw, (400, 480), (400, 380), CYAN)
    save(image, "bigdata_kmeans_steps")


def evaluation():
    image, draw = canvas()
    banner(draw, "Train, tune, test, and deployment use different data and answer different questions")
    boxes = [(25, 105, 370, 700), (410, 105, 755, 700), (795, 105, 1140, 700), (1180, 105, 1575, 700)]
    c = [panel(draw, boxes[i], title, color) for i, (title, color) in enumerate([
        ("1  Training data", BLUE), ("2  Cross-validation", PURPLE), ("3  Held-out test", GREEN), ("4  Deployment", ORANGE)])]
    text_fit(draw, "800 rows\n\nFit preprocessing rules and model parameters.\n\nLearning is allowed here.", c[0], 22, 15, TEXT, False, "center")
    table(draw, (c[1][0], c[1][1], c[1][2], 455), ["Fold", "Fit", "Validate"], [["1", "A+B", "C"], ["2", "A+C", "B"], ["3", "B+C", "A"]], [0.24, 0.38, 0.38], 16)
    text_fit(draw, "Tune choices using training rows only.", (c[1][0], 490, c[1][2], c[1][3]), 19, 14, TEXT, True, "center")
    text_fit(draw, "200 sealed rows\n\nUsed once after tuning ends.\n\nProvides the final generalization estimate.", c[2], 22, 15, TEXT, False, "center")
    text_fit(draw, "New live records\n→ prediction\n→ action\n→ observed outcome\n\nMonitor drift, quality, and latency.", c[3], 22, 15, TEXT, False, "center")
    for i in range(3):
        arrow(draw, (boxes[i][2] + 5, 405), (boxes[i + 1][0] - 5, 405))
    draw.line((570, 735, 965, 735), fill=RED, width=7)
    draw.line((745, 710, 790, 760), fill=RED, width=7)
    draw.line((790, 710, 745, 760), fill=RED, width=7)
    text_fit(draw, "NO test-set feedback into tuning", (515, 700, 1015, 780), 18, 13, RED, True, "center")
    save(image, "bigdata_evaluation_honest")


def system_flow():
    image, draw = canvas()
    banner(draw, "One valid batch analytics flow: trace one machine record through components with different roles")
    labels = [
        ("1  Sources", BLUE, "sensor: 82 C\nlog: RUN\nimage: frame_17"),
        ("2  HDFS", CYAN, "persistent blocks\nB17 + replicas"),
        ("3  Spark", PURPLE, "parse + clean\n82 C, RUN\nfeature row"),
        ("4  Serving store", ORANGE, "SQL: exact row\nGraph: connected path"),
        ("5  Analytics / ML", GREEN, "P(failure)=0.82\nmodel v7"),
        ("6  Dashboard / action", RED, "show evidence\nmaintenance alert"),
    ]
    width = 245
    boxes = []
    for i, item in enumerate(labels):
        x1 = 20 + i * 263
        box = (x1, 120, x1 + width, 700)
        boxes.append(box)
        content = panel(draw, box, item[0], item[1])
        text_fit(draw, item[2], content, 21, 14, TEXT, True, "center")
        if i < 5:
            arrow(draw, (box[2] + 3, 410), (box[2] + 18, 410), CYAN, 5)
    save(image, "bigdata_system_final_intro")


def nosql():
    image, draw = canvas()
    banner(draw, "NoSQL is a family: choose the storage shape from the record structure and required query")
    boxes = [(25, 90, 785, 390), (815, 90, 1575, 390), (25, 420, 785, 755), (815, 420, 1575, 755)]
    specs = [
        ("1  KEY–VALUE", CYAN), ("2  DOCUMENT", GREEN), ("3  COLUMN–FAMILY", ORANGE), ("4  GRAPH", PURPLE),
    ]
    for box, spec in zip(boxes, specs):
        draw.rounded_rectangle(box, radius=16, fill=PANEL, outline=spec[1], width=3)
        text_fit(draw, spec[0], (box[0] + 18, box[1] + 8, box[2] - 18, box[1] + 48), 24, 18, WHITE, True, "center")
    table(draw, (55, 155, 430, 350), ["known key", "opaque value"], [["machine:17", "{status: RUN}"], ["line:L2", "{area: PACK}" ]], [0.44, 0.56], 16)
    text_fit(draw, "Best question: I know the key; return its value.\nNo joins or path traversal.", (455, 150, 750, 350), 19, 14)
    text_fit(draw, '{\n  "machine": "M17",\n  "sensors": {"temp": 82},\n  "tags": ["press", "L2"],\n  "note": optional\n}', (850, 145, 1165, 360), 19, 14, "#a8f0cc")
    text_fit(draw, "Self-contained nested record; documents may have optional fields.\nBest question: retrieve or query complete JSON-like records.", (1190, 145, 1540, 360), 19, 14)
    table(draw, (55, 485, 500, 715), ["row key", "sensor.temp", "sensor.vib", "maint.last"], [["M17", "82", "", "2026-07"], ["M22", "", "4.1", ""], ["M31", "75", "3.2", "2026-06"]], [0.25, 0.25, 0.25, 0.25], 14)
    text_fit(draw, "Very wide sparse rows grouped into column families.\nBest question: read selected columns for one row key at large scale.", (520, 490, 755, 710), 18, 13)
    nodes = [(890, 600, "Supplier S1"), (1080, 520, "Part P8"), (1280, 600, "Batch B42"), (1480, 520, "Machine M3")]
    for i, (x, y, label) in enumerate(nodes):
        draw.ellipse((x - 65, y - 42, x + 65, y + 42), fill="#182b40", outline=[PURPLE, ORANGE, GREEN, CYAN][i], width=4)
        text_fit(draw, label, (x - 58, y - 30, x + 58, y + 30), 16, 12, WHITE, True, "center")
        if i < len(nodes) - 1:
            arrow(draw, (x + 68, y), (nodes[i + 1][0] - 68, nodes[i + 1][1]), YELLOW, 5)
    text_fit(draw, "SUPPLIES", (950, 455, 1040, 495), 14, 11, YELLOW, True, "center")
    text_fit(draw, "USED_IN", (1160, 565, 1245, 600), 14, 11, YELLOW, True, "center")
    text_fit(draw, "PROCESSED_BY", (1350, 455, 1460, 495), 14, 11, YELLOW, True, "center")
    text_fit(draw, "Nodes + directional relationships + properties; best for multi-hop paths.", (850, 680, 1540, 735), 17, 12, TEXT, True, "center")
    save(image, "bigdata_nosql_families")


def main():
    mapreduce()
    spark()
    quality()
    pipeline_modeling()
    deploy_monitor()
    classification()
    forest()
    xgboost()
    kmeans()
    evaluation()
    system_flow()
    nosql()


if __name__ == "__main__":
    main()
