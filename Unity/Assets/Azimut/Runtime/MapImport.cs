using System;
using System.IO;
using UnityEngine;
namespace Azimut {
    public sealed partial class Game {
        bool importing;
        string sourcePath="",metres="800",importMessage="";
        Course beforeImport;
        static string Maps {get{return Path.Combine(Application.persistentDataPath,"Maps");}}
        static Course RestoreMap(string key){
            Guid id;
            if(key.Length!=34||!Guid.TryParseExact(key.Substring(2),"N",out id))return null;
            try{
                using(var file=File.OpenRead(Path.Combine(Maps,key+".azmap"))){
                    var data=new BinaryReader(file);
                    int size=data.ReadInt32();
                    if(size<200||size>2000||file.Length<65540||file.Length>33554432)return null;
                    return new Course(key,size,data.ReadBytes(65536),data.ReadBytes((int)(file.Length-file.Position)));
                }
            }catch(IOException){return null;}
        }
        static Course ParseMap(byte[] image,int width,bool forest){
            var tex=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try{
                if(!ImageConversion.LoadImage(tex,image)||tex.width!=tex.height||tex.width>8192||tex.width<64)
                    throw new InvalidDataException("Нужна квадратная карта от 64 до 8192 пикселей.");
                var mask=new byte[65536];
                for(int y=0;y<256;y++)for(int x=0;x<256;x++){
                    Color32 c=tex.GetPixelBilinear((x+.5f)/256,(y+.5f)/256);
                    int high=Math.Max(c.r,Math.Max(c.g,c.b)),low=Math.Min(c.r,Math.Min(c.g,c.b));
                    int v=c.a<64?1:low>232?1:c.g>c.r+9&&c.g>c.b?c.g<175?3:2:high<196&&low>72&&high-low<18?4:high<=72?5:0;
                    mask[y*256+x]=(byte)v;
                }
                string id=(forest?"IF":"IS")+Guid.NewGuid().ToString("N").ToUpperInvariant();
                return new Course(id,width,mask,image);
            }finally{Destroy(tex);}
        }
        void ImportPanel(){
            GUILayout.Label("Своя карта   ·   эксперимент",text);
            GUILayout.Label("Квадратный PNG или JPG, север сверху.\nБез дистанции. Высоты не читаются.\nРаспознавание цветов приблизительное.",text);
            GUILayout.Label("Полный путь к локальному файлу",text);
            sourcePath=GUILayout.TextField(sourcePath,1024,GUILayout.Height(30));
            GUILayout.Label("Ширина участка в метрах (200–2000)",text);
            metres=GUILayout.TextField(metres,4,GUILayout.Height(30));
            GUILayout.Label(race.Map.Forest?"Классика · лес":"Спринт · город",text);
            if(GUILayout.Button("Загрузить и расставить КП",button,GUILayout.Height(40))){
                try{
                    int size;
                    if(!int.TryParse(metres,out size)||size<200||size>2000)throw new InvalidDataException("Проверьте ширину участка.");
                    var path=sourcePath.Trim().Trim('"');
                    var ext=Path.GetExtension(path).ToLowerInvariant();
                    if(!Path.IsPathRooted(path)||path.StartsWith(@"\\")||!(ext==".png"||ext==".jpg"||ext==".jpeg"))
                        throw new InvalidDataException("Нужен локальный PNG или JPG.");
                    if(new FileInfo(path).Length>25165824)throw new InvalidDataException("Максимум 24 МБ.");
                    var map=ParseMap(File.ReadAllBytes(path),size,race.Map.Forest);
                    beforeImport=race.Map;Load(map);importing=false;page=0;StartPlan();
                }catch(InvalidDataException e){importMessage=e.Message;}
                catch(Exception){importMessage="Не удалось прочитать карту. Проверьте путь.";}
            }
            if(importMessage!="")GUILayout.Label(importMessage,text);
            if(GUILayout.Button("Назад",button))importing=false;
        }
        bool StoreMap(Course map){
            if(!map.Imported)return true;
            try{
                Directory.CreateDirectory(Maps);
                var path=Path.Combine(Maps,map.BaseCode+".azmap");
                if(!File.Exists(path)){
                    using(var file=File.Create(path+".tmp")){
                        var w=new BinaryWriter(file);w.Write(map.Size);w.Write(map.Mask);w.Write(map.Picture);w.Flush();
                    }
                    File.Move(path+".tmp",path);
                }
                return true;
            }catch(Exception){planHint="Не удалось сохранить карту";return false;}
        }
        internal void CheckImport(){
            playback=playing=false;beforeImport=race.Map;
            var jpg=ParseMap(ImageConversion.EncodeToJPG(land.Chart),1200,true);
            if(jpg.Mask.Length!=65536)Debug.LogError("JPEG import failed");
            var bytes=ImageConversion.EncodeToPNG(land.Chart);
            var map=ParseMap(bytes,1200,true);
            Load(map);StartPlan();
            for(int i=0;i<5;i++)Pin(beforeImport.Controls[i]);
            if(draft.Count<3)Debug.LogError("Raster planning failed");
        }
    }
}
