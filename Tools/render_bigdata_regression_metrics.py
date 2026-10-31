from pathlib import Path

from PIL import Image, ImageDraw, ImageFont


ROOT = Path(__file__).resolve().parents[1]
OUTPUT = ROOT / "Assets/Resources/Training/TeachingScreens/level5/bigdata/visuals/bigdata_regression_metrics.png"
MATH_FONT = Path(r"C:\Windows\Fonts\cambria.ttc")
UI_FONT = Path(r"C:\Windows\Fonts\segoeui.ttf")
UI_BOLD_FONT = Path(r"C:\Windows\Fonts\segoeuib.ttf")

WHITE = "#ffffff"
TEXT = "#d8ecf7"
PANEL = "#142233"
OUTLINE = "#536b82"


def font(path: Path, size: int):
    return ImageFont.truetype(str(path), size=size)


def text_width(draw: ImageDraw.ImageDraw, value: str, used_font) -> float:
    return draw.textlength(value, font=used_font)


def baseline_text(draw, x, baseline, value, used_font, fill=WHITE):
    draw.text((x, baseline), value, font=used_font, fill=fill, anchor="ls")
    return x + text_width(draw, value, used_font)


def centered_text(draw, center, value, used_font, fill=WHITE):
    draw.text(center, value, font=used_font, fill=fill, anchor="mm")


def draw_indexed_symbol(draw, x, baseline, symbol, main_font, script_font, subscript=None, superscript=None):
    x = baseline_text(draw, x, baseline, symbol, main_font)
    if subscript:
        draw.text((x + 1, baseline + 3), subscript, font=script_font, fill=WHITE, anchor="lt")
    if superscript:
        draw.text((x + 1, baseline - 48), superscript, font=script_font, fill=WHITE, anchor="lt")
    script_width = max(
        text_width(draw, subscript, script_font) if subscript else 0,
        text_width(draw, superscript, script_font) if superscript else 0,
    )
    return x + script_width + 5


def draw_error_term(draw, x, baseline, main_font, script_font, squared=False, mean_baseline=False, absolute=False):
    opening, closing = ("|", "|") if absolute else ("(", ")")
    x = baseline_text(draw, x, baseline, opening, main_font)
    x = draw_indexed_symbol(draw, x, baseline, "y", main_font, script_font, subscript="i")
    x = baseline_text(draw, x + 8, baseline, " − ", main_font)
    if mean_baseline:
        x = baseline_text(draw, x, baseline, "y\u0304", main_font)
    else:
        x = draw_indexed_symbol(draw, x, baseline, "ŷ", main_font, script_font, subscript="i")
    x = baseline_text(draw, x + 2, baseline, closing, main_font)
    if squared:
        draw.text((x + 2, baseline - 49), "2", font=script_font, fill=WHITE, anchor="lt")
        x += text_width(draw, "2", script_font) + 5
    return x


def draw_sigma(draw, x, baseline, main_font, limit_font, body_drawer):
    sigma_font = font(MATH_FONT, int(main_font.size * 1.45))
    sigma = "\u2211"
    sigma_width = text_width(draw, sigma, sigma_font)
    baseline_text(draw, x, baseline + 8, sigma, sigma_font)
    center_x = x + sigma_width / 2
    centered_text(draw, (center_x, baseline - 63), "n", limit_font)
    centered_text(draw, (center_x, baseline + 38), "i = 1", limit_font)
    return body_drawer(x + sigma_width + 15, baseline)


def draw_sigma_compact(draw, x, baseline, main_font, limit_font, body_drawer):
    sigma_font = font(MATH_FONT, int(main_font.size * 1.30))
    sigma = "\u2211"
    sigma_width = text_width(draw, sigma, sigma_font)
    baseline_text(draw, x, baseline + 5, sigma, sigma_font)
    limit_x = x + sigma_width - 2
    draw.text((limit_x, baseline - 48), "n", font=limit_font, fill=WHITE, anchor="lt")
    draw.text((limit_x, baseline + 1), "i = 1", font=limit_font, fill=WHITE, anchor="lt")
    limit_width = max(text_width(draw, "n", limit_font), text_width(draw, "i = 1", limit_font))
    return body_drawer(limit_x + limit_width + 12, baseline)


def draw_small_fraction(draw, x, baseline, numerator="1", denominator="n"):
    used_font = font(MATH_FONT, 30)
    width = max(text_width(draw, numerator, used_font), text_width(draw, denominator, used_font)) + 20
    centered_text(draw, (x + width / 2, baseline - 33), numerator, used_font)
    draw.line((x, baseline - 10, x + width, baseline - 10), fill=WHITE, width=3)
    centered_text(draw, (x + width / 2, baseline + 17), denominator, used_font)
    return x + width


def draw_formula_row(draw, top, accent, metric, interpretation, formula_drawer):
    left, right = 28, 1772
    bottom = top + 210
    draw.rounded_rectangle((left, top, right, bottom), radius=22, fill=PANEL, outline=OUTLINE, width=2)
    draw.rounded_rectangle((left, top, 285, bottom), radius=22, fill=accent)
    draw.rectangle((255, top, 285, bottom), fill=accent)
    draw.line((1190, top + 18, 1190, bottom - 18), fill=OUTLINE, width=2)

    centered_text(draw, (155, top + 105), metric, font(UI_BOLD_FONT, 58))
    formula_drawer(top + 116)

    interpretation_font = font(UI_FONT, 33)
    lines = interpretation.split("\n")
    start_y = top + 105 - (len(lines) - 1) * 23
    for index, line in enumerate(lines):
        centered_text(draw, (1480, start_y + index * 46), line, interpretation_font, TEXT)


def main():
    image = Image.new("RGB", (1800, 720), "#061326")
    draw = ImageDraw.Draw(image)
    formula_font = font(MATH_FONT, 54)
    script_font = font(MATH_FONT, 27)
    limit_font = font(MATH_FONT, 24)

    def mae(baseline):
        x = draw_small_fraction(draw, 390, baseline) + 28
        draw_sigma(
            draw,
            x,
            baseline,
            formula_font,
            limit_font,
            lambda body_x, body_baseline: draw_error_term(
                draw, body_x, body_baseline, formula_font, script_font, absolute=True
            ),
        )

    def rmse(baseline):
        root_font = font(MATH_FONT, 104)
        root_x = 365
        root_end = baseline_text(draw, root_x, baseline + 10, "\u221a", root_font)
        content_x = root_end - 6
        x = draw_small_fraction(draw, content_x + 12, baseline) + 25
        end = draw_sigma(
            draw,
            x,
            baseline,
            formula_font,
            limit_font,
            lambda body_x, body_baseline: draw_error_term(
                draw, body_x, body_baseline, formula_font, script_font, squared=True
            ),
        )
        draw.line((content_x, baseline - 79, end + 10, baseline - 79), fill=WHITE, width=3)

    def r_squared(baseline):
        x = baseline_text(draw, 400, baseline, "1 −", formula_font)
        fraction_left = x + 28
        fraction_right = 925
        fraction_center = (fraction_left + fraction_right) / 2
        fraction_line_y = baseline - 5
        draw.line((fraction_left, fraction_line_y, fraction_right, fraction_line_y), fill=WHITE, width=3)

        small_main = font(MATH_FONT, 41)
        small_script = font(MATH_FONT, 21)
        small_limit = font(MATH_FONT, 19)

        def measure_error_formula(mean_baseline):
            scratch = Image.new("RGB", (700, 160), "black")
            scratch_draw = ImageDraw.Draw(scratch)
            start = 80
            end = draw_sigma_compact(
                scratch_draw,
                start,
                83,
                small_main,
                small_limit,
                lambda body_x, body_baseline: draw_error_term(
                    scratch_draw,
                    body_x,
                    body_baseline,
                    small_main,
                    small_script,
                    squared=True,
                    mean_baseline=mean_baseline,
                ),
            )
            return end - start

        def draw_fraction_term(term_baseline, mean_baseline):
            width = measure_error_formula(mean_baseline)
            start = fraction_center - width / 2
            draw_sigma_compact(
                draw,
                start,
                term_baseline,
                small_main,
                small_limit,
                lambda body_x, body_baseline: draw_error_term(
                    draw,
                    body_x,
                    body_baseline,
                    small_main,
                    small_script,
                    squared=True,
                    mean_baseline=mean_baseline,
                ),
            )

        draw_fraction_term(baseline - 43, False)
        draw_fraction_term(baseline + 61, True)

    draw_formula_row(draw, 18, "#36a9d0", "1", "Mean absolute error\nAverage absolute miss\nSame unit as target", mae)
    draw_formula_row(draw, 255, "#dd8650", "2", "Root mean squared error\nLarge errors count more\nSame unit as target", rmse)
    draw_formula_row(draw, 492, "#806cc7", "3", "Coefficient of determination\nCompared with mean baseline\nUnitless; can be below zero", r_squared)

    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    image.save(OUTPUT, optimize=True)
    print(OUTPUT)


if __name__ == "__main__":
    main()
