using UnityEngine;
namespace Azimut {
    public sealed partial class Game {
        bool wardrobe;
        readonly string[] haircuts={"Хвост","Короткие","Пучок"};
        readonly string[] styles={"Однотонная","Полосы","Контрастные рукава"};
        readonly string[] fields={"Телосложение","Причёска","Форма","Кожа","Волосы","Майка","Акцент","Обувь"};
        readonly int[,] look={{0,0,1,1,1,0,5,0},{1,1,2,3,0,1,4,5},{0,2,2,0,3,2,6,6},{1,1,1,2,2,3,4,3}};
        readonly Color32[] tonesSkin={new Color32(241,195,163,255),new Color32(211,144,99,255),new Color32(168,99,66,255),new Color32(108,64,43,255)};
        readonly Color32[] tonesHair={new Color32(33,22,18,255),new Color32(78,39,19,255),new Color32(156,66,28,255),new Color32(205,159,83,255)};
        readonly Color32[] cloth={new Color32(243,60,32,255),new Color32(12,134,233,255),new Color32(143,216,26,255),new Color32(255,172,8,255),new Color32(21,36,59,255),new Color32(245,245,237,255),new Color32(135,64,201,255),new Color32(0,187,154,255)};
        int Choices(int row){return row==0?2:row<3?3:row<5?4:8;}
        void ReadOutfits(){
            for(int i=0;i<4;i++)for(int k=0;k<8;k++)
                look[i,k]=Mathf.Clamp(PlayerPrefs.GetInt("kit."+i+"."+k,look[i,k]),0,Choices(k)-1);
        }
        void WardrobePanel(){
            GUILayout.Label("Спортсмен",text);
            if(GUILayout.Button(names[runner]+"   ›",button,GUILayout.Height(39))){runner=(runner+1)%4;Dress();}
            for(int k=0;k<8;k++){
                int value=look[runner,k];
                GUILayout.BeginHorizontal();
                GUILayout.Label(fields[k],text,GUILayout.Width(135));
                string caption=k==0?(value==0?"Женщина":"Мужчина"):k==1?haircuts[value]:k==2?styles[value]:"Цвет "+(value+1);
                var old=GUI.backgroundColor;
                if(k>=3)GUI.backgroundColor=k==3?tonesSkin[value]:k==4?tonesHair[value]:cloth[value];
                if(GUILayout.Button(caption+"   ›",button,GUILayout.Height(34))){
                    look[runner,k]=(value+1)%Choices(k);
                    PlayerPrefs.SetInt("kit."+runner+"."+k,look[runner,k]);Dress();
                }
                GUI.backgroundColor=old;GUILayout.EndHorizontal();
            }
            if(GUILayout.Button("Готово",button,GUILayout.Height(43))){wardrobe=false;PlayerPrefs.Save();Place();}
        }
        internal void CheckKit(){options=false;wardrobe=true;runner=2;Dress();}
    }
}
