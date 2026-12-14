"""Generate fictional, render-verified assets for the local workflow demo."""
from pathlib import Path
import hashlib
import json
import sys

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / ".tools/pdf-runtime"))
from reportlab.lib import colors
from reportlab.lib.styles import getSampleStyleSheet, ParagraphStyle
from reportlab.lib.enums import TA_LEFT
from reportlab.platypus import SimpleDocTemplate, Paragraph, Spacer, Table, TableStyle
from reportlab.lib.pagesizes import A4
from pypdf import PdfReader
import pymupdf
from PIL import Image, ImageDraw, ImageFont

OUT = ROOT / "data/completion-demo"
QA = ROOT / "artifacts/project-ready-20261130/pdf-review"
OUT.mkdir(parents=True, exist_ok=True)
QA.mkdir(parents=True, exist_ok=True)
GREEN = colors.HexColor("#35665A")
styles = getSampleStyleSheet()
styles.add(ParagraphStyle(name="GiveAidTitle", fontName="Helvetica-Bold", fontSize=24, leading=29, textColor=GREEN, spaceAfter=14))
styles.add(ParagraphStyle(name="GiveAidLabel", fontName="Helvetica-Bold", fontSize=10, leading=14, textColor=GREEN, spaceBefore=14, spaceAfter=6))
styles.add(ParagraphStyle(name="GiveAidBody", fontName="Helvetica", fontSize=11, leading=17, alignment=TA_LEFT, spaceAfter=8))
styles.add(ParagraphStyle(name="DemoNotice", fontName="Helvetica-Bold", fontSize=10, leading=15, textColor=GREEN, borderColor=GREEN, borderWidth=1, borderPadding=10, spaceAfter=18))


def paragraph(text, style="GiveAidBody"):
    return Paragraph(text, styles[style])


def footer(canvas, doc):
    canvas.setStrokeColor(GREEN)
    canvas.line(46, 45, A4[0] - 46, 45)
    canvas.setFont("Helvetica", 8)
    canvas.setFillColor(GREEN)
    canvas.drawString(46, 31, "Give-AID local demonstration | Fictional data | No real transaction")
    canvas.drawRightString(A4[0] - 46, 31, str(doc.page))


def build(name, content):
    path = OUT / name
    doc = SimpleDocTemplate(str(path), pagesize=A4, leftMargin=46, rightMargin=46, topMargin=45, bottomMargin=65)
    doc.build(content, onFirstPage=footer, onLaterPages=footer)
    reader = PdfReader(path)
    assert len(reader.pages) == 1
    assert "DEMONSTRATION" in reader.pages[0].extract_text()
    with pymupdf.open(path) as rendered:
        rendered[0].get_pixmap(matrix=pymupdf.Matrix(1.25, 1.25)).save(QA / (path.stem + ".png"))
    return path


build("volunteer-cv.pdf", [
    paragraph("Volunteer Candidate", "GiveAidTitle"),
    paragraph("DEMONSTRATION CV - FICTIONAL CANDIDATE", "DemoNotice"),
    paragraph("Profile", "GiveAidLabel"),
    paragraph("A sample volunteer who enjoys organizing community activities, preparing learning materials, and supporting participants. This document demonstrates CV upload and private review; it does not describe a real person."),
    paragraph("Relevant experience", "GiveAidLabel"),
    paragraph("Community support: practiced sorting books, preparing activity checklists, and welcoming participants in a fictional volunteer exercise."),
    paragraph("Event logistics: practiced checking materials against a packing list and recording supply counts for a sample activity."),
    paragraph("Skills", "GiveAidLabel"),
    paragraph("Teamwork, clear communication, checklist preparation, spreadsheet basics, and attention to detail."),
    paragraph("Availability", "GiveAidLabel"),
    paragraph("Two hours on a weekend, with orientation before the first activity."),
    paragraph("Contact", "GiveAidLabel"),
    paragraph("candidate@example.invalid - demonstration address only. The application form stores the selected demo member's own snapshot separately."),
])

for public in (False, True):
    table = Table([
        ["Item", "Quantity", "Unit Price", "Amount (USD)"],
        ["Volunteer checklist printing", "1", "$0.25", "$0.25"],
        ["TOTAL", "", "", "$0.25"],
    ], colWidths=[255, 55, 95, 95], hAlign="LEFT")
    table.setStyle(TableStyle([
        ("BACKGROUND", (0, 0), (-1, 0), GREEN), ("TEXTCOLOR", (0, 0), (-1, 0), colors.white),
        ("FONTNAME", (0, 0), (-1, 0), "Helvetica-Bold"), ("FONTNAME", (0, -1), (-1, -1), "Helvetica-Bold"),
        ("FONTSIZE", (0, 0), (-1, -1), 10), ("TOPPADDING", (0, 0), (-1, -1), 12),
        ("BOTTOMPADDING", (0, 0), (-1, -1), 12), ("ALIGN", (1, 1), (-1, -1), "RIGHT"),
        ("LINEBELOW", (0, 1), (-1, 1), .5, colors.HexColor("#D8E2DD")),
    ]))
    build("receipt-public.pdf" if public else "receipt-original.pdf", [
        paragraph("Sample Receipt", "GiveAidTitle"),
        paragraph("DEMONSTRATION RECEIPT - NOT A REAL PAYMENT", "DemoNotice"),
        paragraph("Reference: GIVEAID-DEMO-CHECKLIST-001"),
        paragraph("Purpose: a clearly labeled local sample for the expense review and public receipt workflow."),
        Spacer(1, 14), table, Spacer(1, 18),
        paragraph("Public copy" if public else "Original supporting copy", "GiveAidLabel"),
        paragraph("Internal sample reference removed from this public demonstration copy." if public else "Internal sample reference: DEMO-INTERNAL-ONLY-001. This is fictional, not a supplier or bank identifier."),
        paragraph("No supplier, reimbursement, or actual delivery is claimed. The $0.25 amount exists only to demonstrate the local Sandbox project ledger."),
    ])

image = Image.new("RGB", (1200, 675), "#F8F6EF")
draw = ImageDraw.Draw(image)
font_file = "C:/Windows/Fonts/arial.ttf"
font = lambda size: ImageFont.truetype(font_file, size)
draw.rounded_rectangle((65, 60, 1135, 615), radius=30, fill="#E1ECE5")
draw.text((105, 94), "Give-AID", font=font(38), fill="#35665A")
draw.text((105, 170), "Ready to make a difference", font=font(55), fill="#173E36")
draw.text((105, 253), "Learn. Organize. Support your community.", font=font(30), fill="#35665A")
for x, title, subtitle in [(105, "01  ORIENTATION", "Understand the activity"), (455, "02  PREPARATION", "Check the materials"), (805, "03  TEAMWORK", "Support the group")]:
    draw.rounded_rectangle((x, 355, x + 290, 505), radius=16, fill="#FFFEFA")
    draw.text((x + 18, 380), title, font=font(22), fill="#35665A")
    draw.text((x + 18, 435), subtitle, font=font(20), fill="#173E36")
draw.text((105, 555), "DEMO ILLUSTRATION - NO REAL ACTIVITY CLAIM", font=font(20), fill="#35665A")
image.save(OUT / "volunteer-orientation.png", optimize=True)
manifest = {p.name: {"bytes": p.stat().st_size, "sha256": hashlib.sha256(p.read_bytes()).hexdigest()} for p in OUT.iterdir() if p.suffix in (".pdf", ".png")}
(OUT / "assets.json").write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf8")
print(json.dumps({"assets": list(manifest), "pdfPagesRendered": 3, "reviewDirectory": str(QA)}))
