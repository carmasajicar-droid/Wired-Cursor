using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
internal static class WhiteCheck {
    static void Require(bool ok,string msg){if(!ok)throw new Exception(msg);}
    internal static int Run(bool sheet){
        string dir="White-"+DateTime.Now.ToString("yyyyMMdd-HHmmssfff");Directory.CreateDirectory(dir);
        using(var log=File.CreateText(Path.Combine(dir,"result.txt")))try{
            var s=new Settings{DotOnly=true};
            if(sheet)s.SelectSkin(11);else{
            string file=Path.Combine(dir,"sample.pet");
            using(var menu=s.Skins(delegate{s.Preferences(file,true);})){
                foreach(ToolStripMenuItem option in menu.DropDownItems)if(option.Text=="White Smoke")option.PerformClick();
            }
            s=new Settings();s.Preferences(file,false);
            Require(s.White && s.Solid && s.SkinId==11 && s.DotOnly && s.Laser && !s.Fox,"prefs");
            s.SelectSkin(10);Require(s.Fire==4 && !s.White,"fox");s.SelectSkin(11);
            using(var guard=new PointerGuard(true)){
                guard.Frame(true,true);Require(guard.WaitIdle() && guard.starts==1 && !guard.fallback,"dry hide");
                guard.Frame(false,false);Require(guard.WaitIdle() && guard.dryRestored,"dry release");
            }
            log.WriteLine("Menu, prefs, switch and dry guard PASS");}
            var rect=new Rectangle(0,0,800,400);
            var desk=new Desktop(new[]{rect},new[]{1f});
            using(var render=new Renderer())
            using(var tile=new Bitmap(800,400,PixelFormat.Format32bppPArgb))
            using(var g=Graphics.FromImage(tile))
            using(var board=new Bitmap(1200,600))
            using(var page=Graphics.FromImage(board))
            using(var font=new Font("Segoe UI",11)){
                page.Clear(Color.White);page.FillRectangle(Brushes.MidnightBlue,600,0,600,600);
                using(var dark=new SolidBrush(Color.FromArgb(25,30,42)))page.FillRectangle(dark,600,0,600,600);
                for(int j=0;j<3;j++){
                    var m=new Motion();s.Spot.Set(1,0,1,2);s.CatPercent=new[]{75,135,200}[j];
                    int flags=0;bool slept=false;
                    for(int i=0;i<195;i++){
                        if(i==32)m=new Motion();
                        s.DotOnly=i%2==0;
                        Point p=i<32?new Point(340,180):new Point(Math.Min(635,180+10*(i-32)),175);
                        if(i==34)s.Spot.Set(2,2,1,1);
                        m.Step(desk,0,desk.ScaleAt(0,s.Height),p,i==8,i==16,0,1f/30,i==24);
                        m.Skin(s,desk,1f/30);
                        if(sheet && i==7){m.Cat=new Cat{Position=new PointF(274,184),toward=1};s.DotOnly=m.DotOnly=true;}
                        if(m.Cat.leftPaw>.1f)flags|=1;
                        if(m.Cat.rightPaw>.1f)flags|=2;
                        if(m.Cat.startle>.1f)flags|=4;
                        if(sheet && i!=7 && i!=58 && i!=57 && i<=165)continue;
                        var cable=new Cable(m,desk);
                        g.Clear(Color.Transparent);render.Draw(g,m,cable,desk);
                        Require(!m.Cat.Vulpine && m.Fox==null && m.Tip==p && m.DotOnly==s.DotOnly && tile.GetPixel(p.X,p.Y).A>180 && cable.Bounds(m,rect).Contains(p),"point "+i);
                        if(j==1 && (i==57 || i==58))tile.Save(Path.Combine(dir,i==57?"laser.png":"dot.png"),ImageFormat.Png);
                        int pose=(sheet?i==7:i==114)?0:i==58?1:i>165 && render.SleepCount>0 && !slept?2:-1;
                        if(pose<0)continue;
                        if(pose==2)slept=true;
                        Point at=Point.Round(m.Cat.Position);
                        log.WriteLine("{0}% pose={1} frame={2} rest={3} Z={4}",s.CatPercent,pose,i,m.Cat.Rest,render.SleepCount);
                        for(int side=0;side<2;side++){
                            int x=side*600+pose*200,y=j*200;
                            page.DrawString(new[]{"Стойка","Бег","Сон"}[pose]+"   "+s.CatPercent+"%",font,side==0?Brushes.SlateGray:Brushes.LightSteelBlue,x+26,y+16);
                            page.DrawImage(tile,new Rectangle(x+4,y+42,192,156),new Rectangle(at.X-96,at.Y-88,192,156),GraphicsUnit.Pixel);
                        }
                    }
                    Require((sheet || flags==7) && slept,"react/sleep "+flags);
                }
                board.Save(Path.Combine(dir,"white.png"),ImageFormat.Png);
            }
            log.WriteLine(sheet?"Visual sheet PASS, static frontal pose, simulated run and sleep":"PASS 585 frames");return 0;
        }catch(Exception e){log.WriteLine(e);return 126;}
    }
}
