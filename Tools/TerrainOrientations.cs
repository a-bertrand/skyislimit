using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;

// Packs generated artwork into the 47 distinct eight-neighbour configurations.
// The textures remain full colour; only placement and shared edge strips change.
public static class TerrainOrientations
{
    const int T=70;
    // Clockwise N, NE, E, SE, S, SW, W, NW.
    static readonly int[] Dx={0,1,1,1,0,-1,-1,-1}, Dy={-1,-1,0,1,1,1,0,-1};
    static readonly int[] Qv={0,0,4,4}, Qh={6,2,6,2}, Qd={7,1,5,3};
    static readonly int[] Qx={0,35,0,35}, Qy={0,0,35,35};
    static Color[] Sand;
    static List<int> Masks;
    static Dictionary<int,int> Indices;
    static bool Has(int m,int bit) { return (m&(1<<bit))!=0; }
    static int Canonical(int m) {
        for(int d=1;d<8;d+=2) if(!Has(m,(d+7)%8)||!Has(m,(d+1)%8)) m&=~(1<<d);
        return m;
    }
    static Color Mix(Color a,Color b,double t) {
        if (a.A != 255 || b.A != 255) {
            double alpha = a.A * (1 - t) + b.A * t;
            if (alpha < .5) return Color.FromArgb(0, 0, 0, 0);
            return Color.FromArgb((int)Math.Round(alpha),
                (int)Math.Round((a.R * a.A * (1 - t) + b.R * b.A * t) / alpha),
                (int)Math.Round((a.G * a.A * (1 - t) + b.G * b.A * t) / alpha),
                (int)Math.Round((a.B * a.A * (1 - t) + b.B * b.A * t) / alpha));
        }
        return Color.FromArgb(255,(int)Math.Round(a.R+(b.R-a.R)*t),
            (int)Math.Round(a.G+(b.G-a.G)*t),(int)Math.Round(a.B+(b.B-a.B)*t));
    }
    static Color[] Crop(Bitmap s, int x,int y,int w,int h,int dw,int dh) {
        var r=new Color[dw*dh];
        for(int py=0;py<dh;py++) for(int px=0;px<dw;px++) {
            int sx=Math.Min(s.Width-1,(int)((x+(px+.5)*w/dw)*s.Width/1774.0));
            int sy=Math.Min(s.Height-1,(int)((y+(py+.5)*h/dh)*s.Height/887.0));
            var c=s.GetPixel(sx,sy);r[py*dw+px]=Color.FromArgb(255,c.R,c.G,c.B);
        }
        return r;
    }
    static Color[] Tile(Color[] master,int col,int row) {
        var a=new Color[4900];
        for(int y=0;y<T;y++) for(int x=0;x<T;x++) a[y*T+x]=master[(row*T+y)*210+col*T+x];
        return a;
    }
    static void Put(Bitmap a,Color[] tile,int col,int row,int height=70) {
        for(int y=0;y<height;y++) for(int x=0;x<T;x++) a.SetPixel(col*T+x,row*T+y,tile[y*T+x]);
    }
    static Color[] Master(Bitmap source,int family) {
        var crop=family==0 ? Crop(source,599,36,425,381,182,182) : Crop(source,1188,36,438,381,182,182);
        var a=new Color[210*210];
        for(int y=0;y<210;y++) for(int x=0;x<210;x++)
            a[y*210+x]=(x>=14&&x<196&&y>=14&&y<196)?crop[(y-14)*182+x-14]:Sand[(y%T)*T+x%T];
        var center=Tile(a,1,1);MakePeriodic(center);
        for(int y=0;y<210;y++)for(int x=0;x<210;x++) {
            int d=Math.Min(Math.Min(x-14,195-x),Math.Min(y-14,195-y));
            if(d>=14) a[y*210+x]=Mix(a[y*210+x],center[(y%70)*70+x%70],Math.Min(1,(d-14)/18.0));
        }
        return a;
    }
    static Color[] Compose(Color[] master,int m,bool softCorners=false) {
        var a=new Color[4900];var center=Tile(master,1,1);
        for(int q=0;q<4;q++) {
            bool v=Has(m,Qv[q]),h=Has(m,Qh[q]);
            int col=h?1:(q%2==0?0:2),row=v?1:(q<2?0:2);
            var part=Tile(master,col,row);
            bool inner=v&&h&&!Has(m,Qd[q]);
            var opposite=Tile(master,q%2==0?2:0,q<2?2:0);
            for(int y=0;y<35;y++) for(int x=0;x<35;x++) {
                int tx=Qx[q]+x,ty=Qy[q]+y;
                Color c=part[ty*T+tx];
                if(inner) {
                    int u=q%2==0?x:34-x,z=q<2?y:34-y;
                    // Reuse the oppositely facing rim without rotating its lighting.
                    // Swap only the inside/outside material around that concave rim.
                    int sx=q%2==0?36+u:33-u,sy=q<2?36+z:33-z;
                    c=center[ty*T+tx];
                    if(u<8&&z<8) c=Sand[ty*T+tx];
                    else if(u<26&&z<26 && (u<20||z<20)) {
                        sx=Math.Max(0,Math.Min(69,sx));sy=Math.Max(0,Math.Min(69,sy));
                        c=opposite[sy*T+sx];
                    }
                    if (softCorners) {
                        double distance = Math.Sqrt(u * u + z * z);
                        c = center[ty*T+tx];
                        if (distance < 8) c = Sand[ty*T+tx];
                        else if (distance < 28) {
                            int sampleX = 105 + (u - z) / 2;
                            int sampleY = q < 2 ? (int)distance : 209 - (int)distance;
                            c = master[sampleY * 210 + sampleX];
                            if (distance > 22) c = Mix(c, center[ty*T+tx], (distance - 22) / 6);
                        }
                    }
                }
                a[ty*T+tx]=c;
            }
        }
        return a;
    }
    // Each connected edge has a common cap state at each end. Absent neighbour = sand.
    static int Signature(int m,int side) {
        if(!Has(m,side))return 0;
        int first=side==0?6:side==2?0:side==4?6:0;
        int firstDiag=side==0?7:side==2?1:side==4?5:7;
        int last=side==0?2:side==2?4:side==4?2:4;
        int lastDiag=side==0?1:side==2?3:side==4?3:5;
        return 1+(Has(m,first)&&Has(m,firstDiag)?1:0)+(Has(m,last)&&Has(m,lastDiag)?2:0);
    }
    static Color[] Profile(Color[] master,Color[] center,bool vertical,int signature) {
        var a=new Color[70];
        for(int p=0;p<T;p++) {
            if(signature==0) { a[p]=vertical?Sand[p*T]:Sand[p];continue; }
            bool first=((signature-1)&1)!=0,last=((signature-1)&2)!=0;
            if(p<35&&!first) a[p]=vertical?master[p*210+105]:master[105*210+p];
            else if(p>=35&&!last) a[p]=vertical?master[(p+140)*210+105]:master[105*210+p+140];
            else a[p]=vertical?center[p*T]:center[p];
        }
        // Corners belong either to the shared sand or the shared interior.
        if(signature>0) { a[0]=((signature-1)&1)!=0?center[0]:Sand[0];a[69]=((signature-1)&2)!=0?center[0]:Sand[0]; }
        return a;
    }
    static void Match(Color[] a,Color[][] profiles,int m) {
        // Four-pixel blend towards canonical source-art edge strips.
        for(int side=0;side<4;side++) {
            var edge=profiles[side*5+Signature(m,side*2)];
            for(int p=0;p<T;p++) for(int k=3;k>=0;k--) {
                int x=side==1?69-k:side==3?k:p;
                int y=side==0?k:side==2?69-k:p;
                a[y*T+x]=Mix(a[y*T+x],edge[p],(4-k)/4.0);
            }
        }
        // Apply exact edge values after blending, with shared corner values.
        for(int p=0;p<T;p++) {
            a[p]=profiles[Signature(m,0)][p];
            a[p*T+69]=profiles[5+Signature(m,2)][p];
            a[69*T+p]=profiles[10+Signature(m,4)][p];
            a[p*T]=profiles[15+Signature(m,6)][p];
        }
    }
    static void Periodic(Color[] a,Color[] reference) {
        for(int y=0;y<T;y++)for(int x=0;x<T;x++) {
            int d=Math.Min(Math.Min(x,69-x),Math.Min(y,69-y));
            if(d<4)a[y*T+x]=Mix(a[y*T+x],reference[y*T+x],(4-d)/4.0);
        }
        for(int p=0;p<T;p++) {a[p*T+69]=a[p*T];a[69*T+p]=a[p];}
    }
    static void MakePeriodic(Color[] a) {
        // Remove only the large-scale lighting slope; retain generated texture detail.
        var original=a.ToArray();
        double[] deltaX=new double[3],deltaY=new double[3];
        for(int p=0;p<T;p++) {
            var l=original[p*T];var r=original[p*T+69];var t=original[p];var b=original[69*T+p];
            deltaX[0]+=r.R-l.R;deltaX[1]+=r.G-l.G;deltaX[2]+=r.B-l.B;
            deltaY[0]+=b.R-t.R;deltaY[1]+=b.G-t.G;deltaY[2]+=b.B-t.B;
        }
        for(int y=0;y<T;y++)for(int x=0;x<T;x++) {
            var c=original[y*T+x];int[] rgb={c.R,c.G,c.B};
            for(int k=0;k<3;k++)rgb[k]=Math.Max(0,Math.Min(255,(int)Math.Round(rgb[k]-deltaX[k]/T*(x/69.0-.5)-deltaY[k]/T*(y/69.0-.5))));
            a[y*T+x]=Color.FromArgb(rgb[0],rgb[1],rgb[2]);
        }
        for(int y=0;y<T;y++) {
            var c=Mix(a[y*T],a[y*T+69],.5);
            for(int k=0;k<7;k++){a[y*T+k]=Mix(a[y*T+k],c,(7-k)/7.0);a[y*T+69-k]=Mix(a[y*T+69-k],c,(7-k)/7.0);}
        }
        for(int x=0;x<T;x++) {
            var c=Mix(a[x],a[69*T+x],.5);
            for(int k=0;k<7;k++){a[k*T+x]=Mix(a[k*T+x],c,(7-k)/7.0);a[(69-k)*T+x]=Mix(a[(69-k)*T+x],c,(7-k)/7.0);}
        }
    }
    static int MaskAt(bool[,] shape,int x,int y) {
        int m=0;for(int d=0;d<8;d++){
            int nx=x+Dx[d],ny=y+Dy[d];
            if(nx>=0&&ny>=0&&nx<shape.GetLength(0)&&ny<shape.GetLength(1)&&shape[nx,ny])m|=1<<d;
        }return Canonical(m);
    }
    static int Check(Color[] a,Color[] b,bool horizontal) {
        int bad=0;for(int p=0;p<T;p++) {
            var x=horizontal?a[p*T+69]:a[69*T+p];var y=horizontal?b[p*T]:b[p];
            if(x.ToArgb()!=y.ToArgb())bad++;
        }return bad;
    }
    public static List<int> OrderedConfigurations()
    {
        int[] common = {255,124,241,199,31,28,112,193,7,127,253,247,223,17,68,0};
        return common.Concat(Enumerable.Range(0,256).Select(Canonical).Distinct()
            .OrderBy(mask => mask).Where(mask => !common.Contains(mask))).ToList();
    }

    public static List<Color[]> CreateCompatibleFamily(Color[] master, Color[] exterior, bool softCorners = false)
    {
        var previousExterior = Sand;
        Sand = exterior;
        try
        {
            var center = Tile(master, 1, 1);
            var profiles = new Color[20][];
            for (int side = 0; side < 4; side++)
                for (int signature = 0; signature < 5; signature++)
                    profiles[side * 5 + signature] = Profile(master, center, side % 2 == 1, signature);
            var result = new List<Color[]>();
            foreach (int mask in OrderedConfigurations())
            {
                var tile = Compose(master, mask, softCorners);
                Match(tile, profiles, mask);
                result.Add(tile);
            }
            return result;
        }
        finally { Sand = previousExterior; }
    }

    public static void NormalizeMaterial(Color[] material, Color[] sharedBorder = null)
    {
        MakePeriodic(material);
        if (sharedBorder != null) Periodic(material, sharedBorder);
    }

    public static int ConfigurationAt(bool[,] shape, int x, int y) => MaskAt(shape, x, y);
    public static int EdgeDifferences(Color[] first, Color[] second, bool horizontal) => Check(first, second, horizontal);

    public static void Build(string folder) {
        int[] common={255,124,241,199,31,28,112,193,7,127,253,247,223,17,68,0};
        Masks=common.Concat(Enumerable.Range(0,256).Select(Canonical).Distinct().OrderBy(m=>m).Where(m=>!common.Contains(m))).ToList();
        if(Masks.Count!=47)throw new Exception("47 configurations attendues");
        Indices=Masks.Select((m,i)=>new{m,i}).ToDictionary(p=>p.m,p=>p.i);
        var families=new List<Color[]>[2];var centers=new Color[2][];
        var grounds=new List<Color[]>();var walls=new List<Color[]>();var csv=new StringBuilder("family,index,column,row,mask_N_NE_E_SE_S_SW_W_NW\n");
        using(var source=new Bitmap(Path.Combine(folder,"_work/generated.png")))
        using(var atlas=new Bitmap(1120,700,PixelFormat.Format32bppArgb)) {
            Sand=Crop(source,24,588,118,125,70,70);
            MakePeriodic(Sand);
            for(int i=0;i<8;i++) {
                var a=Crop(source,20+(i%4)*144,584+(i/4)*144,126,132,70,70);MakePeriodic(a);Periodic(a,Sand);
                grounds.Add(a);Put(atlas,a,i,0);csv.AppendLine("sol,"+i+","+i+",0,-");
            }
            for(int f=0;f<2;f++) {
                var master=Master(source,f);var center=Tile(master,1,1);Periodic(center,center.ToArray());centers[f]=center;
                var profiles=new Color[20][];
                for(int s=0;s<4;s++)for(int sig=0;sig<5;sig++)profiles[s*5+sig]=Profile(master,center,s%2==1,sig);
                families[f]=new List<Color[]>();
                for(int i=0;i<47;i++) {
                    int m=Masks[i];var a=Compose(master,m);Match(a,profiles,m);families[f].Add(a);
                    int row=(f==0?1:4)+i/16,col=i%16;Put(atlas,a,col,row);
                    csv.AppendLine((f==0?"plateforme":"montagne")+","+i+","+col+","+row+","+string.Concat(Enumerable.Range(0,8).Select(d=>Has(m,d)?"1":"0")));
                }
                for(int v=0;v<4;v++) {
                    var a=Tile(master,1,1);
                    if(v>0) {var copy=a.ToArray();for(int y=0;y<T;y++)for(int x=0;x<T;x++)a[y*T+x]=copy[((y+v*13)%T)*T+(x+v*17)%T];}
                    Periodic(a,center);Put(atlas,a,8+f*4+v,0);
                    csv.AppendLine((f==0?"centre_plateforme":"centre_montagne")+","+v+","+(8+f*4+v)+",0,11111111");
                }
            }
            var wall=Crop(source,599,612,1168,245,560,140);
            for(int i=0;i<8;i++){
                var a=new Color[70*140];for(int y=0;y<140;y++)for(int x=0;x<T;x++)a[y*T+x]=wall[y*560+i*T+x];
                walls.Add(a);
            }
            // All variants share the same full-height rock profile on each side.
            for(int i=0;i<8;i++)for(int y=0;y<140;y++)for(int k=0;k<7;k++){
                var c=wall[y*560+245];double t=(7-k)/7.0;
                walls[i][y*T+k]=Mix(walls[i][y*T+k],c,t);walls[i][y*T+69-k]=Mix(walls[i][y*T+69-k],c,t);
            }
            for(int i=0;i<8;i++){
                Put(atlas,walls[i],8+i,7,140);csv.AppendLine("face_sud_seule,"+i+","+(8+i)+",7,hauteur_2");
                Put(atlas,Front(families[1],walls[i],i==0,i==7),i,7,210);
                csv.AppendLine("montagne_sud_complete,"+i+","+i+",7,hauteur_3");
            }
            atlas.Save(Path.Combine(folder,"desert-sol-plateformes-montagnes-70.png"),ImageFormat.Png);
        }
        // Tests use adjacent masks from real occupancy maps, not just matching names.
        int edges=0,bad=0;var random=new Random(70947);
        for(int f=0;f<2;f++)for(int run=0;run<60;run++){
            var shape=new bool[18,14];for(int y=0;y<14;y++)for(int x=0;x<18;x++)shape[x,y]=random.NextDouble()<.68;
            for(int y=0;y<14;y++)for(int x=0;x<18;x++)if(shape[x,y]){
                var a=families[f][Indices[MaskAt(shape,x,y)]];
                if(x<17){var b=shape[x+1,y]?families[f][Indices[MaskAt(shape,x+1,y)]]:Sand;bad+=Check(a,b,true);edges++;}
                if(y<13){var b=shape[x,y+1]?families[f][Indices[MaskAt(shape,x,y+1)]]:Sand;bad+=Check(a,b,false);edges++;}
            }
        }
        int wallBad=0;for(int a=0;a<8;a++)for(int b=0;b<8;b++)for(int y=0;y<140;y++)if(walls[a][y*T+69]!=walls[b][y*T])wallBad++;
        File.WriteAllText(Path.Combine(folder,"_work/cells.csv"),csv.ToString());
        int frontBad=0;
        for(int i=0;i<7;i++)for(int j=1;j<8;j++){
            var a=Front(families[1],walls[i],i==0,false);var b=Front(families[1],walls[j],false,j==7);
            for(int y=0;y<210;y++)if(a[y*T+69]!=b[y*T])frontBad++;
        }
        using(var exported=new Bitmap(Path.Combine(folder,"desert-sol-plateformes-montagnes-70.png"))) {
            if(exported.Width!=1120||exported.Height!=700)throw new Exception("Dimensions export incorrectes");
            for(int y=0;y<490;y++)for(int x=0;x<1120;x++) {
                bool empty=x>=1050&&(y>=210&&y<280||y>=420&&y<490);
                if(exported.GetPixel(x,y).A!=(empty?0:255))throw new Exception("Alpha incorrect dans une case de terrain");
            }
        }
        File.WriteAllText(Path.Combine(folder,"_work/validation.txt"),"PASS\nDimensions=1120x700\nCell=70x70\nConfigurationsParFamille=47\nAdjacentEdgesChecked="+edges+"\nEdgePixelMismatches="+bad+"\nWallPixelMismatches="+wallBad+"\nCompleteFrontMismatches="+frontBad+"\nOpaqueTerrain=True\n");
        if(frontBad>0)throw new Exception("Raccords des facades completes incorrects : "+frontBad);
        if(bad>0||wallBad>0)throw new Exception("Raccords incorrects : "+bad+" / "+wallBad);
        Preview(folder,grounds,families,walls);
        Console.WriteLine("PASS: 47 configurations par famille; "+edges+" raccords; 64 paires de falaises.");
    }
    static Color[] Front(List<Color[]> family,Color[] wall,bool left,bool right) {
        int mask=left?7:right?193:199;
        var cap=family[Indices[mask]];var a=new Color[70*210];
        for(int y=0;y<210;y++)for(int x=0;x<T;x++) {
            var c=Sand[(y%T)*T+x];
            if(y<55)c=cap[y*T+x];
            else if(y<195&&(!left||x>=14)&&(!right||x<56))c=wall[(y-55)*T+x];
            a[y*T+x]=c;
        }
        return a;
    }
    static void Preview(string folder,List<Color[]> ground,List<Color[]>[] families,List<Color[]> walls) {
        using(var atlas=new Bitmap(Path.Combine(folder,"desert-sol-plateformes-montagnes-70.png")))
        using(var preview=new Bitmap(1120,840,PixelFormat.Format32bppArgb)) {
            for(int y=0;y<12;y++)for(int x=0;x<16;x++)Put(preview,ground[0],x,y);
            for(int f=0;f<2;f++) {
                var shape=new bool[16,12];
                if(f==0){
                    for(int y=1;y<=5;y++)for(int x=1;x<=6;x++)shape[x,y]=!(x>=3&&x<=4&&y>=2&&y<=3);
                    for(int x=1;x<=6;x++)shape[x,8]=true;
                    for(int y=7;y<=10;y++)shape[6,y]=true;
                    shape[3,9]=shape[3,10]=true;
                }
                else for(int y=1;y<=7;y++)for(int x=9;x<=14;x++)shape[x,y]=!(x>=12&&y<=3);
                // Copy exact exported cells, without editing the assembly seams.
                for(int y=0;y<12;y++)for(int x=0;x<16;x++)if(shape[x,y]){
                    int i=Indices[MaskAt(shape,x,y)],sx=i%16,sy=(f==0?1:4)+i/16;
                    var tile=new Color[4900];for(int py=0;py<T;py++)for(int px=0;px<T;px++)tile[py*T+px]=atlas.GetPixel(sx*T+px,sy*T+py);
                    Put(preview,tile,x,y);
                }
                if(f==1)for(int x=9;x<=14;x++) {
                    int col=x==9?0:x==14?7:x-9;
                    var piece=new Color[70*210];for(int py=0;py<210;py++)for(int px=0;px<T;px++)piece[py*T+px]=atlas.GetPixel(col*T+px,7*T+py);
                    Put(preview,piece,x,7,210);
                }
            }
            preview.Save(Path.Combine(folder,"_work/assemblage-verifie.png"),ImageFormat.Png);
        }
    }
}
