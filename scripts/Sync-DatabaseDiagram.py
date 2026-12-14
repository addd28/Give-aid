"""Sync editable ERD and render its current schema preview from the SQL reference."""
from pathlib import Path
import copy, html, re, xml.etree.ElementTree as ET
from PIL import Image, ImageDraw, ImageFont

root=Path(__file__).resolve().parent.parent
source=(root/'database/reference/GiveAidDB_SQLServer.sql').read_text(encoding='utf-8-sig')
tables={}
for match in re.finditer(r'^\s*CREATE TABLE \[dbo\]\.\[(\w+)\]\s*\(\s*(.*?)^\s*\);',source,re.M|re.S):
    cols=[]
    for col in re.finditer(r'^\s*\[(\w+)\]\s+((?:nvarchar|varchar|datetime2|decimal|char)\([^\r\n)]+\)|int|bigint|tinyint|bit|rowversion)([^\r\n]*)',match[2],re.M):
        cols.append((col[1],col[2]+(' ?' if 'NOT NULL' not in col[3] else '')))
    tables[match[1]]=cols
assert len(tables)==16 and sum(map(len,tables.values()))==184
path=root/'docs/diagrams/GiveAid_Database_ERD.drawio'
tree=ET.parse(path); document=tree.getroot(); document.set('modified','2026-11-03T00:00:00.000Z')
added=[col for col in tables['Donations'] if col[0] in {'DonorName','DonorEmail','GuestCheckoutHash','GuestAccessTokenHash','GuestAccessExpiresAtUtc','ReceiptEmailStatus','ReceiptEmailSentAtUtc','ReceiptEmailLeaseUntilUtc'}]
for diagram in document.findall('diagram'):
    cells={cell.get('id'):cell for cell in diagram.iter('mxCell')}
    prefix=diagram.get('id'); parent_id=prefix+'_T_Donations'
    if parent_id in cells:
        container=cells[parent_id]; geom=container.find('mxGeometry')
        if prefix+'_F_Donations_DonorName' not in cells:
            cutoff=float(geom.get('y'))+float(geom.get('height')); delta=24*len(added)
            # Make room below the longer Donations card on each existing page.
            for cell in cells.values():
                g=cell.find('mxGeometry')
                if g is not None and cell.get('parent')=='1' and float(g.get('y','0'))>=cutoff:
                    g.set('y',str(float(g.get('y'))+delta))
                if cell.get('edge')=='1':
                    for point in cell.iter('mxPoint'):
                        if float(point.get('y','0'))>=cutoff: point.set('y',str(float(point.get('y'))+delta))
            geom.set('height',str(float(geom.get('height'))+delta))
            page_root=diagram.find('mxGraphModel/root')
            for i,(name,typ) in enumerate(added):
                for kind in ['R','K','F','D']:
                    original=cells[prefix+'_'+kind+'_Donations_RowVersion']
                    cell=copy.deepcopy(original);cell.set('id',prefix+'_'+kind+'_Donations_'+name)
                    cell.set('value',name if kind=='F' else typ if kind=='D' else '')
                    cell.find('mxGeometry').set('y',str(472+i*24));page_root.append(cell)
        cells[prefix+'_D_Donations_UserId'].set('value','int ?')
        for cell in cells.values():
            if cell.get('edge')=='1' and 'Donations_UserId' in str(cell.attrib):
                cell.set('style',cell.get('style','')+'dashed=1;')
    for cell in diagram.iter('mxCell'):
        value=cell.get('value','')
        for a,b in [('176 cột','184 cột'),('176 columns','184 columns'),('66 CHECK','70 CHECK'),('29 index','30 index')]: value=value.replace(a,b)
        if cell.get('id')=='rules_indexes_line_2_0': value='Donations: DonationCode UQ; user/key WHERE UserId IS NOT NULL; guest scope/key WHERE scope IS NOT NULL.'
        if cell.get('id')=='rules_operations_line_2_0': value='Idempotency theo user hoặc checkout guest do server ký; capability có hạn cho pay/lookup.'
        cell.set('value',value)
    model=diagram.find('mxGraphModel')
    bottom=max((float(c.find('mxGeometry').get('y','0'))+float(c.find('mxGeometry').get('height','0'))
                for c in diagram.iter('mxCell') if c.get('parent')=='1' and c.find('mxGeometry') is not None),default=0)
    model.set('pageHeight',str(max(float(model.get('pageHeight','0')),bottom+100)))
tree.write(path,encoding='utf-8',xml_declaration=True)

# A code-native engineering diagram, generated afresh (no editing raster evidence).
names=list(tables); width=2820; margin=60; card_width=630; gap=55; row_y=[]; y=145
for i in range(4):
    row_y.append(y);y+=max(62+24*len(tables[n]) for n in names[i*4:i*4+4])+65
relations=re.findall(r'CONSTRAINT \[(FK_\w+)\] FOREIGN KEY \(\[(\w+)\]\)\s+REFERENCES \[dbo\]\.\[(\w+)\]',source)
height=y+90+len(relations)//2*26+100
image=Image.new('RGB',(width,height),'#f5f7f9'); draw=ImageDraw.Draw(image)
font_path='C:/Windows/Fonts/segoeui.ttf'; bold_path='C:/Windows/Fonts/segoeuib.ttf'
fonts={size:ImageFont.truetype(font_path,size) for size in [18,19,21,30]}
bold=ImageFont.truetype(bold_path,22)
svg=[f'<svg xmlns="http://www.w3.org/2000/svg" width="{width}" height="{height}" viewBox="0 0 {width} {height}"><rect width="100%" height="100%" fill="#f5f7f9"/>']
def text(x,y,value,size=19,color='#233b4b',strong=False):
    draw.text((x,y),value,font=bold if strong else fonts[size],fill=color)
    svg.append(f'<text x="{x}" y="{y+size}" font-family="Segoe UI,Arial,sans-serif" font-size="{size}" fill="{color}" font-weight="{700 if strong else 400}">{html.escape(value)}</text>')
def rect(x,y,w,h,fill,stroke=None):
    draw.rectangle((x,y,x+w,y+h),fill=fill,outline=stroke)
    svg.append(f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="{fill}" stroke="{stroke or fill}"/>')
text(margin,28,'GIVE-AID | Current database / GuestDonations',30)
text(margin,78,'16 tables / 184 columns / 19 FK / 70 CHECK / 30 nonclustered indexes | ? = nullable | Ngos and Partners independent',21)
for i,name in enumerate(names):
    x=margin+(i%4)*(card_width+gap);y0=row_y[i//4];h=62+24*len(tables[name])
    rect(x,y0,card_width,h,'#ffffff','#c8d6df');rect(x,y0,card_width,42,'#087e69')
    text(x+14,y0+6,name,21,'#ffffff',True)
    for j,(col,typ) in enumerate(tables[name]):
        cy=y0+52+j*24
        if j%2==0:rect(x+1,cy-1,card_width-2,24,'#eef3f5')
        text(x+12,cy,col,18)
        text(x+397,cy,typ,18,'#536c7a')
text(margin,y,'Foreign keys (NO ACTION). Donations.UserId is optional; guest capability is not a Users role.',21)
for i,(constraint,col,parent) in enumerate(relations):
    table=constraint[3:].removesuffix('_'+col)
    text(margin+(i%2)*1370,y+42+(i//2)*26,f'{table}.{col} -> {parent}.Id',18)
svg.append('</svg>')
(root/'docs/diagrams/GiveAid_Database_ERD_Current.svg').write_text(''.join(svg),encoding='utf-8')
image.save(root/'docs/diagrams/GiveAid_Database_ERD_Preview.png')
print('Updated drawio and rendered current SVG/PNG: 16 tables, 184 columns, 19 FK.')
