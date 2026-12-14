using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;

// Layout and technical export of ImageGen artwork, without synthesizing art textures.
public static class DesertAtlas70Processor
{
    const int Cell = 70;
    const int Unit = 35;
    const int Columns = 16;
    const int Rows = 9;
    static readonly Color Empty = Color.FromArgb(0,0,0,0);
    static readonly Color Sand = ColorTranslator.FromHtml("#BD6B49");
    static readonly Color PathColor = ColorTranslator.FromHtml("#D3AB7B");
    static readonly Color Rock = ColorTranslator.FromHtml("#994F42");
    static readonly Color Rim = ColorTranslator.FromHtml("#D58E5B");
    static readonly Color Shallow = ColorTranslator.FromHtml("#648D8B");
    static readonly Color Deep = ColorTranslator.FromHtml("#354E59");
    static readonly Color Metal = ColorTranslator.FromHtml("#8B8990");
    static readonly Color Dark = ColorTranslator.FromHtml("#493441");
    static readonly Color[] Palette = new[] {
        "#261F2D", "#493441", "#714743", "#994F42", "#BD6B49", "#D58E5B",
        "#B28262", "#D3AB7B", "#E8C99B", "#F0DFC0", "#354E59", "#456D75",
        "#648D8B", "#91B0A3", "#555660", "#8B8990"
    }.Select(ColorTranslator.FromHtml).ToArray();

    public static bool Inside(int column, int row, int x, int y)
    {
        const int inset = 7;
        if (column == 3 && row < 3) return false;
        if (row == 3) {
            if (column == 0) return !(x < inset && y < inset);
            if (column == 1) return !(x >= Unit-inset && y < inset);
            if (column == 2) return !(x < inset && y >= Unit-inset);
            return !(x >= Unit-inset && y >= Unit-inset);
        }
        bool within=(column != 0 || x >= inset) && (column != 2 || x < Unit-inset)
            && (row != 0 || y >= inset) && (row != 2 || y < Unit-inset);
        if(!within) return false;
        if(column==0 && row==0) return x+y>=2*inset+4;
        if(column==2 && row==0) return Unit-1-x+y>=2*inset+4;
        if(column==0 && row==2) return x+Unit-1-y>=2*inset+4;
        if(column==2 && row==2) return 2*Unit-2-x-y>=2*inset+4;
        return true;
    }

    static void Box(Graphics g, Color color, float x, float y, float w, float h)
    {
        using (var b = new SolidBrush(color)) g.FillRectangle(b, x*Cell, y*Cell, w*Cell, h*Cell);
    }
    static void Oval(Graphics g, Color color, float x, float y, float w, float h)
    {
        using (var b = new SolidBrush(color)) g.FillEllipse(b, x*Cell, y*Cell, w*Cell, h*Cell);
    }

    public static void Guide(string destination)
    {
        using (var image = new Bitmap(Columns*Cell, Rows*Cell, PixelFormat.Format32bppArgb)) {
            using (var g = Graphics.FromImage(image)) {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.None;
                for (int kit=0; kit<4; kit++) for (int row=0; row<4; row++) for (int col=0; col<4; col++) {
                    if (col==3 && row<3) continue;
                    for (int y=0; y<Unit; y++) for (int x=0; x<Unit; x++) {
                        bool inside = Inside(col,row,x,y);
                        Color color = kit==0 ? (inside ? PathColor : Sand)
                            : kit==1 ? (inside ? Sand : Color.Transparent)
                            : kit==2 ? (inside ? Shallow : Sand) : (inside ? Deep : Shallow);
                        if (kit==1 && inside && (!Inside(col,row,x-2,y) || !Inside(col,row,x+2,y)
                            || !Inside(col,row,x,y-2) || !Inside(col,row,x,y+2))) color=Rim;
                        using (var b = new SolidBrush(color)) g.FillRectangle(b,(kit*4+col)*Cell+x*2,row*Cell+y*2,2,2);
                    }
                }
                for (int col=0; col<4; col++) Box(g,Sand,col,4,1,1);
                Box(g,Rock,4,4,5,2);
                Box(g,Rim,4,4,5,0.12f);
                Box(g,Dark,4,5.85f,5,0.15f);
                Box(g,Rock,9,4,2,2);
                Box(g,PathColor,9.2f,4,1.6f,2);
                Box(g,Rock,11,4,1,2);
                for (int k=0; k<7; k++) Box(g,Rim,11.08f,4.07f+k*0.28f,0.84f,0.08f);
                Box(g,Rock,12,4,2,2);
                Oval(g,Dark,12.3f,4.4f,1.4f,1.6f);
                Box(g,Dark,12.3f,5.25f,1.4f,0.75f);
                Box(g,Metal,14.2f,4.3f,1.6f,1.45f);
                Oval(g,Metal,14.2f,4.08f,1.6f,0.5f);
                Box(g,Dark,14.35f,5.7f,0.2f,0.25f);
                Box(g,Dark,15.45f,5.7f,0.2f,0.25f);
                Box(g,Rim,15.75f,4.6f,0.15f,0.6f);

                Box(g,PathColor,1.3f,7,0.4f,1.85f);
                Oval(g,Shallow,0.12f,6.15f,2.76f,1.2f);
                Oval(g,Shallow,0.55f,6.02f,1.9f,1.25f);
                Box(g,PathColor,3.85f,7.15f,0.3f,1.7f);
                Box(g,PathColor,3.5f,6.6f,0.25f,1.1f);
                Box(g,PathColor,4.25f,6.6f,0.25f,1.1f);
                Oval(g,Shallow,3.1f,6.2f,0.9f,1.05f);
                Oval(g,Shallow,4.02f,6.15f,0.87f,1.15f);
                Oval(g,Rock,5.12f,7.4f,1.76f,1.4f);
                Oval(g,Rim,5.2f,7.3f,1.45f,0.85f);
                Oval(g,Rock,7.1f,8.35f,0.8f,0.5f);
                Box(g,PathColor,8.45f,8.2f,0.1f,0.65f);
                Box(g,PathColor,8.2f,8.35f,0.6f,0.1f);
                Box(g,PathColor,8.3f,8.1f,0.1f,0.5f);
                Box(g,PathColor,8.65f,8.05f,0.1f,0.6f);
                for (int k=0; k<3; k++) Oval(g,Shallow,9.1f+k*0.2f,8.15f+k*0.08f,0.35f,0.65f);
                Box(g,Metal,10.1f,8.15f,0.8f,0.7f);
                Box(g,Dark,11.42f,7.35f,0.16f,1.5f);
                Box(g,Shallow,11.28f,7.15f,0.44f,0.32f);
                Box(g,Metal,11.15f,8.75f,0.7f,0.12f);
                Box(g,Metal,12.1f,8.35f,1.8f,0.45f);
                Box(g,Dark,12.1f,8.3f,0.2f,0.55f);
                Box(g,Dark,13.7f,8.3f,0.2f,0.55f);
                Box(g,Metal,14.12f,8.45f,1.76f,0.35f);
            }
            image.Save(destination,ImageFormat.Png);
        }
    }

    // The user-selected source is the artistic reference. Only crop and pack it;
    // do not synthesize transitions, quantize its palette, or halve its resolution.
    public static void BuildFaithful(string source, string destination)
    {
        using (var art = new Bitmap(source))
        using (var atlas = new Bitmap(1120,630,PixelFormat.Format32bppArgb)) {
            var squares = new[] {
                new Rectangle(19,18,311,276), new Rectangle(434,16,291,278),
                new Rectangle(850,18,307,276), new Rectangle(1271,18,312,276)
            };
            var corners = new[] {
                new Rectangle(4,308,413,103), new Rectangle(425,308,406,103),
                new Rectangle(839,308,416,103), new Rectangle(1261,308,399,103)
            };
            for (int kit=0;kit<4;kit++) {
                PackFaithful(art,atlas,squares[kit],kit*4,0,3,3,false,true);
                PackFaithful(art,atlas,corners[kit],kit*4,3,4,1,false,kit!=1);
            }
            PackFaithful(art,atlas,new Rectangle(7,417,397,104),0,4,4,1,false,true);
            PackFaithful(art,atlas,new Rectangle(412,416,534,195),4,4,5,2,false,false);
            PackFaithful(art,atlas,new Rectangle(950,416,190,215),9,4,2,2,false,true);
            PackFaithful(art,atlas,new Rectangle(1140,416,108,215),11,4,1,2,false,true);
            PackFaithful(art,atlas,new Rectangle(1248,416,216,215),12,4,2,2,false,true);
            PackFaithful(art,atlas,new Rectangle(1470,417,200,219),14,4,2,2,true,false);
            PackFaithful(art,atlas,new Rectangle(0,581,340,334),0,6,3,3,true,false);
            PackFaithful(art,atlas,new Rectangle(321,627,229,288),3,6,2,3,true,false);
            PackFaithful(art,atlas,new Rectangle(496,708,242,200),5,7,2,2,true,false);
            PackFaithful(art,atlas,new Rectangle(736,826,106,88),7,8,1,1,true,false);
            PackFaithful(art,atlas,new Rectangle(840,793,98,120),8,8,1,1,true,false);
            PackFaithful(art,atlas,new Rectangle(941,814,103,100),9,8,1,1,true,false);
            PackFaithful(art,atlas,new Rectangle(1044,813,105,102),10,8,1,1,true,false);
            PackFaithful(art,atlas,new Rectangle(1155,681,92,235),11,7,1,2,true,false);
            PackFaithful(art,atlas,new Rectangle(1248,824,216,92),12,8,2,1,true,false);
            PackFaithful(art,atlas,new Rectangle(1466,825,204,90),14,8,2,1,true,false);
            atlas.Save(destination,ImageFormat.Png);
        }
    }

    static void PackFaithful(Bitmap source, Bitmap target, Rectangle crop,
        int column, int row, int cellsWide, int cellsHigh, bool fit, bool opaque)
    {
        int width=cellsWide*70,height=cellsHigh*70,drawWidth=width,drawHeight=height;
        int offsetX=0,offsetY=0;
        if(fit) {
            double scale=Math.Min((width-4)/(double)crop.Width,(height-4)/(double)crop.Height);
            drawWidth=(int)Math.Round(crop.Width*scale);
            drawHeight=(int)Math.Round(crop.Height*scale);
            offsetX=(width-drawWidth)/2; offsetY=height-drawHeight-2;
        }
        var pixels=new Color[drawWidth*drawHeight];
        for(int y=0;y<drawHeight;y++) for(int x=0;x<drawWidth;x++) {
            var color=Sample(source,crop,(x+0.5)/drawWidth,(y+0.5)/drawHeight);
            if(opaque && color.A<240) {
                // Extend only the irregular transparent perimeter to the cell edge,
                // using the nearest existing source color, without redrawing materials.
                bool found=false;
                for(int radius=1;radius<24 && !found;radius++)
                for(int dy=-radius;dy<=radius && !found;dy++)
                for(int dx=-radius;dx<=radius && !found;dx++) {
                    if(Math.Abs(dx)!=radius && Math.Abs(dy)!=radius) continue;
                    int sx=Math.Max(0,Math.Min(drawWidth-1,x+dx));
                    int sy=Math.Max(0,Math.Min(drawHeight-1,y+dy));
                    var neighbor=Sample(source,crop,(sx+0.5)/drawWidth,(sy+0.5)/drawHeight);
                    if(neighbor.A>=240) { color=neighbor;found=true; }
                }
            }
            pixels[y*drawWidth+x]=opaque ? Color.FromArgb(255,color.R,color.G,color.B)
                : color.A<128 ? Empty : color;
        }
        if(fit) KeepMainSilhouette(pixels,drawWidth,drawHeight);
        for(int y=0;y<drawHeight;y++) for(int x=0;x<drawWidth;x++)
            target.SetPixel(column*70+offsetX+x,row*70+offsetY+y,pixels[y*drawWidth+x]);
    }

    public static void Build(string source, string atlas, string folder)
    {
        using (var generated = new Bitmap(source))
        using (var logical = new Bitmap(Columns*Unit,Rows*Unit,PixelFormat.Format32bppArgb)) {
            // These crop windows describe the selected v2 ImageGen source, in its
            // 1671x941 reference coordinates. No new material textures are drawn.
            var sand = new Color[4][];
            using(var strip=new Bitmap(Path.Combine(folder,"ground-source.png"))) {
                for (int i=0;i<4;i++) sand[i]=StripMaterial(strip,i);
            }
            var path = Material(generated,new Rectangle(115,110,90,90),PathColor);
            var shallow = Material(generated,new Rectangle(968,80,100,100),Shallow);
            var deep = Material(generated,new Rectangle(1375,90,100,100),Deep);
            var rim = Material(generated,new Rectangle(510,420,75,20),Rim);
            for (int i=1;i<4;i++) SharedBorder(sand[i],sand[0]);
            for (int kit=0;kit<4;kit++) {
                Color[] main = kit==0 ? path : kit==1 ? sand[0] : kit==2 ? shallow : deep;
                Color[] around = kit<3 ? sand[0] : shallow;
                for (int row=0;row<4;row++) for (int col=0;col<4;col++) {
                    if (col==3 && row<3) continue;
                    for (int y=0;y<Unit;y++) for (int x=0;x<Unit;x++) {
                        bool inside=Inside(col,row,x,y);
                        Color color=inside ? main[y*Unit+x] : around[y*Unit+x];
                        if (kit==1) {
                            if (!inside) color=Empty;
                            else if (!Inside(col,row,x-2,y) || !Inside(col,row,x+2,y)
                                || !Inside(col,row,x,y-2) || !Inside(col,row,x,y+2)) color=rim[y*Unit+x];
                        }
                        logical.SetPixel((kit*4+col)*Unit+x,row*Unit+y,color);
                    }
                }
            }
            for (int col=0;col<4;col++) for (int y=0;y<Unit;y++) for (int x=0;x<Unit;x++)
                logical.SetPixel(col*Unit+x,4*Unit+y,sand[col][y*Unit+x]);

            CopyArt(generated,logical,new Rectangle(401,414,549,200),4,4,5,2,true,false);
            CopyArt(generated,logical,new Rectangle(950,414,190,219),9,4,2,2,true,false);
            CopyArt(generated,logical,new Rectangle(1140,414,108,219),11,4,1,2,true,false);
            CopyArt(generated,logical,new Rectangle(1248,414,219,219),12,4,2,2,true,false);
            CopyArt(generated,logical,new Rectangle(1470,417,200,219),14,4,2,2,false,true);
            CopyArt(generated,logical,new Rectangle(0,581,340,334),0,6,3,3,false,true);
            CopyArt(generated,logical,new Rectangle(321,627,229,288),3,6,2,3,false,true);
            CopyArt(generated,logical,new Rectangle(496,708,242,200),5,7,2,2,false,true);
            CopyArt(generated,logical,new Rectangle(736,826,106,88),7,8,1,1,false,true);
            CopyArt(generated,logical,new Rectangle(840,793,98,120),8,8,1,1,false,true);
            CopyArt(generated,logical,new Rectangle(941,814,103,100),9,8,1,1,false,true);
            CopyArt(generated,logical,new Rectangle(1044,813,105,102),10,8,1,1,false,true);
            CopyArt(generated,logical,new Rectangle(1155,681,92,235),11,7,1,2,false,true);
            CopyArt(generated,logical,new Rectangle(1248,824,216,92),12,8,2,1,false,true);
            CopyArt(generated,logical,new Rectangle(1466,825,204,90),14,8,2,1,false,true);
            MatchWallConnections(logical);

            using (var final = Enlarge(logical)) {
                Validate(final,sand,atlas,folder);
                final.Save(atlas,ImageFormat.Png);
                Preview(final,Path.Combine(folder,"assembly-preview.png"));
            }
        }
    }

    static Color Quantize(Color input, bool opaque, Color fallback)
    {
        if (!opaque && input.A<128) return Empty;
        if (input.A<128) input=fallback;
        Color best=Palette[0]; long distance=long.MaxValue;
        foreach (var candidate in Palette) {
            int r=input.R-candidate.R,g=input.G-candidate.G,b=input.B-candidate.B;
            long d=2*r*r+3*g*g+b*b;
            if (d<distance) { distance=d; best=candidate; }
        }
        return best;
    }

    static Color Sample(Bitmap source, Rectangle reference, double u, double v)
    {
        int x=(int)Math.Floor((reference.X+u*reference.Width)*source.Width/1671.0);
        int y=(int)Math.Floor((reference.Y+v*reference.Height)*source.Height/941.0);
        return source.GetPixel(Math.Max(0,Math.Min(source.Width-1,x)),Math.Max(0,Math.Min(source.Height-1,y)));
    }

    static Color[] Material(Bitmap source, Rectangle rectangle, Color fallback)
    {
        var pixels=new Color[Unit*Unit];
        for(int y=0;y<Unit;y++) for(int x=0;x<Unit;x++)
            pixels[y*Unit+x]=Quantize(Sample(source,rectangle,(x+0.5)/Unit,(y+0.5)/Unit),true,fallback);
        // Make opposing edges identical, including the four corners.
        for(int y=0;y<Unit;y++) pixels[y*Unit+Unit-1]=pixels[y*Unit];
        for(int x=0;x<Unit;x++) pixels[(Unit-1)*Unit+x]=pixels[x];
        return pixels;
    }

    static Color[] StripMaterial(Bitmap source, int column)
    {
        var pixels=new Color[Unit*Unit];
        for(int y=0;y<Unit;y++) for(int x=0;x<Unit;x++) {
            int sx=Math.Min(source.Width-1,(int)((column+(x+0.5)/Unit)*source.Width/4));
            int sy=Math.Min(source.Height-1,(int)((y+0.5)*source.Height/Unit));
            pixels[y*Unit+x]=Quantize(source.GetPixel(sx,sy),true,Sand);
        }
        for(int y=0;y<Unit;y++) pixels[y*Unit+Unit-1]=pixels[y*Unit];
        for(int x=0;x<Unit;x++) pixels[(Unit-1)*Unit+x]=pixels[x];
        return pixels;
    }

    static void SharedBorder(Color[] target, Color[] reference)
    {
        for(int y=0;y<Unit;y++) for(int x=0;x<Unit;x++)
            if(x<2 || x>=Unit-2 || y<2 || y>=Unit-2) target[y*Unit+x]=reference[y*Unit+x];
    }

    static void CopyArt(Bitmap source, Bitmap target, Rectangle rectangle, int col, int row, int w, int h, bool opaque, bool fit)
    {
        int width=w*Unit,height=h*Unit;
        int drawWidth=width,drawHeight=height,offsetX=0,offsetY=0;
        if(fit) {
            double scale=Math.Min((width-2)/(double)rectangle.Width,(height-2)/(double)rectangle.Height);
            drawWidth=Math.Max(1,(int)Math.Round(rectangle.Width*scale));
            drawHeight=Math.Max(1,(int)Math.Round(rectangle.Height*scale));
            offsetX=(width-drawWidth)/2;
            offsetY=height-drawHeight-1;
        }
        var pixels=new Color[drawWidth*drawHeight];
        for(int y=0;y<drawHeight;y++) for(int x=0;x<drawWidth;x++)
            pixels[y*drawWidth+x]=Quantize(Sample(source,rectangle,(x+0.5)/drawWidth,(y+0.5)/drawHeight),opaque,Rock);
        if(!opaque) KeepMainSilhouette(pixels,drawWidth,drawHeight);
        for(int y=0;y<drawHeight;y++) for(int x=0;x<drawWidth;x++)
            target.SetPixel(col*Unit+offsetX+x,row*Unit+offsetY+y,pixels[y*drawWidth+x]);
    }

    static void KeepMainSilhouette(Color[] pixels, int width, int height)
    {
        var visited=new bool[pixels.Length]; var largest=new List<int>();
        for(int seed=0;seed<pixels.Length;seed++) {
            if(visited[seed] || pixels[seed].A==0) continue;
            var component=new List<int>(); var queue=new Queue<int>();
            queue.Enqueue(seed); visited[seed]=true;
            while(queue.Count>0) {
                int p=queue.Dequeue(); component.Add(p); int px=p%width,py=p/width;
                for(int dy=-1;dy<=1;dy++) for(int dx=-1;dx<=1;dx++) {
                    int nx=px+dx,ny=py+dy;
                    if(nx<0 || ny<0 || nx>=width || ny>=height) continue;
                    int n=ny*width+nx;
                    if(!visited[n] && pixels[n].A>0) { visited[n]=true; queue.Enqueue(n); }
                }
            }
            if(component.Count>largest.Count) largest=component;
        }
        var keep=new HashSet<int>(largest);
        for(int p=0;p<pixels.Length;p++) if(!keep.Contains(p)) pixels[p]=Empty;
    }

    static void MatchWallConnections(Bitmap image)
    {
        for(int y=0;y<2*Unit;y++) for(int k=0;k<2;k++) {
            Color a=image.GetPixel(5*Unit+k,4*Unit+y);
            Color b=image.GetPixel(6*Unit-1-k,4*Unit+y);
            Color seam=Quantize(Color.FromArgb((a.R+b.R)/2,(a.G+b.G)/2,(a.B+b.B)/2),true,Rock);
            for(int col=4;col<=8;col++) {
                if(col>4) image.SetPixel(col*Unit+k,4*Unit+y,seam);
                if(col<8) image.SetPixel((col+1)*Unit-1-k,4*Unit+y,seam);
            }
        }
    }

    static Bitmap Enlarge(Bitmap source)
    {
        var result=new Bitmap(source.Width*2,source.Height*2,PixelFormat.Format32bppArgb);
        for(int y=0;y<source.Height;y++) for(int x=0;x<source.Width;x++) {
            Color c=source.GetPixel(x,y);
            result.SetPixel(x*2,y*2,c); result.SetPixel(x*2+1,y*2,c);
            result.SetPixel(x*2,y*2+1,c); result.SetPixel(x*2+1,y*2+1,c);
        }
        return result;
    }

    static void Validate(Bitmap image, Color[][] sand, string destination, string folder)
    {
        if(image.Width!=1120 || image.Height!=630) throw new InvalidDataException("Incorrect atlas dimensions");
        var allowed=new HashSet<int>(Palette.Select(c=>c.ToArgb()));
        var used=new HashSet<int>(); int occupied=0;
        for(int row=0;row<Rows;row++) for(int col=0;col<Columns;col++) {
            bool drawn=false;
            for(int y=0;y<Cell;y++) for(int x=0;x<Cell;x++) {
                Color p=image.GetPixel(col*Cell+x,row*Cell+y);
                if(p.A!=0 && p.A!=255) throw new InvalidDataException("Partial alpha remains");
                if(p.A>0) {
                    if(!allowed.Contains(p.ToArgb())) throw new InvalidDataException("Color outside shared palette");
                    used.Add(p.ToArgb()); drawn=true;
                }
                if(row<4 && col%4==3 && row<3 && p.A!=0) throw new InvalidDataException("An unused transition cell is not clear");
                if(row<4 && !(col>=4 && col<8) && !(col%4==3 && row<3) && p.A!=255)
                    throw new InvalidDataException("A terrain tile contains transparency");
            }
            if(drawn) occupied++;
        }
        for(int a=0;a<4;a++) for(int b=0;b<4;b++) for(int p=0;p<Unit;p++) {
            if(sand[a][p*Unit].ToArgb()!=sand[b][p*Unit+Unit-1].ToArgb()
                || sand[a][p].ToArgb()!=sand[b][(Unit-1)*Unit+p].ToArgb())
                throw new InvalidDataException("Sand variants do not share matching borders");
        }
        for(int a=4;a<8;a++) for(int b=5;b<=8;b++) for(int y=0;y<2*Cell;y++)
            if(image.GetPixel((a+1)*Cell-1,4*Cell+y).ToArgb()!=image.GetPixel(b*Cell,4*Cell+y).ToArgb())
                throw new InvalidDataException("Cliff connections do not match");
        CheckTransitionEdges(image);
        string report="PASS\nAtlas="+destination+"\nDimensions=1120x630\nCell=70x70\nGrid=16x9\nPixelsPerUnit=70\n"+
            "OccupiedCells="+occupied+"\nOpaquePaletteColors="+used.Count+"\nAlpha=0 or 255\n"+
            "PixelBlocks=2x2\nGroundEdges=all 16 variant pairs match\nCliffEdges=all valid middle/end connections match\n"+
            "TerrainOpacity=pass\nUnusedTransitionCells=transparent\nTransitionEdges=4 kits, including concave corners, pass\n";
        File.WriteAllText(Path.Combine(folder,"validation.txt"),report);
        Console.WriteLine(report);
    }

    static bool FixtureInside(int x,int y)
    {
        return x>=1 && x<=5 && y>=1 && y<=5 && !(x<=2 && y<=2);
    }

    static Color FixturePixel(Bitmap atlas,int kit,int x,int y,int px,int py)
    {
        if(!FixtureInside(x,y)) {
            if(kit==1) return Empty;
            return kit==3 ? atlas.GetPixel(9*Cell+px,Cell+py) : atlas.GetPixel(px,4*Cell+py);
        }
        int col=!FixtureInside(x-1,y) ? 0 : !FixtureInside(x+1,y) ? 2 : 1;
        int row=!FixtureInside(x,y-1) ? 0 : !FixtureInside(x,y+1) ? 2 : 1;
        if(col==1 && row==1) {
            if(!FixtureInside(x-1,y-1)) {col=0;row=3;}
            else if(!FixtureInside(x+1,y-1)) {col=1;row=3;}
            else if(!FixtureInside(x-1,y+1)) {col=2;row=3;}
            else if(!FixtureInside(x+1,y+1)) {col=3;row=3;}
        }
        return atlas.GetPixel((kit*4+col)*Cell+px,row*Cell+py);
    }

    static void CheckTransitionEdges(Bitmap atlas)
    {
        for(int kit=0;kit<4;kit++) for(int y=0;y<7;y++) for(int x=0;x<7;x++) for(int p=0;p<Cell;p++) {
            if(x<6 && FixturePixel(atlas,kit,x,y,Cell-1,p).ToArgb()!=FixturePixel(atlas,kit,x+1,y,0,p).ToArgb())
                throw new InvalidDataException("Horizontal transition seam in kit "+kit+" at "+x+","+y);
            if(y<6 && FixturePixel(atlas,kit,x,y,p,Cell-1).ToArgb()!=FixturePixel(atlas,kit,x,y+1,p,0).ToArgb())
                throw new InvalidDataException("Vertical transition seam in kit "+kit+" at "+x+","+y);
        }
    }

    static void Blit(Bitmap atlas, Bitmap preview, int sourceColumn, int sourceRow, int destColumn, int destRow, int w, int h)
    {
        for(int y=0;y<h*Cell;y++) for(int x=0;x<w*Cell;x++) {
            Color p=atlas.GetPixel(sourceColumn*Cell+x,sourceRow*Cell+y);
            if(p.A!=0) preview.SetPixel(destColumn*Cell+x,destRow*Cell+y,p);
        }
    }

    static void RectangleKit(Bitmap atlas, Bitmap preview, int kit, int x, int y, int w, int h)
    {
        for(int row=0;row<h;row++) for(int col=0;col<w;col++) {
            int sx=col==0 ? 0 : col==w-1 ? 2 : 1;
            int sy=row==0 ? 0 : row==h-1 ? 2 : 1;
            Blit(atlas,preview,kit*4+sx,sy,x+col,y+row,1,1);
        }
    }

    static void Preview(Bitmap atlas, string destination)
    {
        using(var preview=new Bitmap(16*Cell,10*Cell,PixelFormat.Format32bppArgb)) {
            for(int y=0;y<10;y++) for(int x=0;x<16;x++) Blit(atlas,preview,(x*3+y)%4,4,x,y,1,1);
            RectangleKit(atlas,preview,0,1,1,7,4);
            RectangleKit(atlas,preview,2,10,1,5,4);
            RectangleKit(atlas,preview,3,11,2,3,2);
            RectangleKit(atlas,preview,1,4,6,6,2);
            for(int x=4;x<10;x++) Blit(atlas,preview,x==4 ? 4 : x==9 ? 8 : 5+(x%3),4,x,8,1,2);
            Blit(atlas,preview,9,4,8,8,2,2);
            Blit(atlas,preview,11,4,7,8,1,2);
            Blit(atlas,preview,12,4,4,8,2,2);
            Blit(atlas,preview,0,6,0,6,3,3);
            Blit(atlas,preview,3,6,0,0,2,3);
            Blit(atlas,preview,5,7,12,7,2,2);
            Blit(atlas,preview,14,4,14,7,2,2);
            Blit(atlas,preview,10,8,11,7,1,1);
            Blit(atlas,preview,11,7,8,1,1,2);
            Blit(atlas,preview,8,8,10,6,1,1);
            Blit(atlas,preview,9,8,15,3,1,1);
            preview.Save(destination,ImageFormat.Png);
        }
    }
}
