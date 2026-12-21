using System;
using UnityEngine;
namespace Azimut {
    public sealed partial class Game {
        bool pairPanel,pairEnabled;
        string host="",roomNumber="",peerNotice="";
        PairLink link;
        Transform peer;
        float receivedAt,sendAt;
        internal void CheckPairPanel(){showRanking=false;ClearField();Load(new Course(false));running=false;pairPanel=true;}
        void PairPanel(){
            GUILayout.Label("Вдвоём по локальной сети",text);
            GUILayout.Label("Только доверенная сеть, два ПК с Unity.\nВыберите одинаковый код дистанции,\nусловия, GPS и номер группы.\nНа каждом ПК укажите IPv4 второго.\nСтарт и таймер у каждого свои.",text);
            GUILayout.Label("Частный IPv4 другого ПК",text);
            host=GUILayout.TextField(host,15,GUILayout.Height(30));
            GUILayout.Label("Номер группы · 4–8 цифр",text);
            roomNumber=GUILayout.TextField(roomNumber,8,GUILayout.Height(30));
            if(GUILayout.Button("Включить на этот забег",button,GUILayout.Height(38))){
                if(!PairLink.Private(host)||host=="127.0.0.1"||roomNumber.Length<4||Array.Exists(roomNumber.ToCharArray(),c=>c<'0'||c>'9'))
                    peerNotice="Проверьте адрес и номер группы";
                else{peerNotice="";pairEnabled=true;pairPanel=false;mass=false;}
            }
            if(peerNotice!="")GUILayout.Label(peerNotice,text);
            if(GUILayout.Button("Одиночный режим",button)){pairEnabled=pairPanel=false;peerNotice="";}
            if(GUILayout.Button("Назад",button))pairPanel=false;
        }
        void Disconnect(){
            if(link!=null){link.Dispose();link=null;}
            if(peer)Destroy(peer.gameObject);
            pairEnabled=false;peerNotice="";
        }
        void JoinPair(){
            if(!pairEnabled||race.Map.Custom||race.Map.Imported)return;
            pairEnabled=false;
            try{
                link=new PairLink(host,race.Map.Code+"-"+weather+season+lightMode+"-"+gps+"-"+roomNumber,race.Map.Size);
                peer=Instantiate(athlete);var shirt=peer.Find("Spine/Jersey");
                shirt.GetComponent<Renderer>().sharedMaterial=land.RacePrint(shirt.GetComponent<MeshFilter>().sharedMesh,cloth[7],cloth[5],1,21,11);
                peer.gameObject.SetActive(false);sendAt=0;receivedAt=-100;
            }catch(Exception){Disconnect();peerNotice="Сеть недоступна";}
        }
        void PollPair(){
            if(link==null)return;
            float now=Time.unscaledTime;
            try{
                if(now>=sendAt){
                    sendAt=now+.125f;
                    link.Send(race.Position,race.Heading,race.Time,race.Finished);
                }
                bool changed=link.Poll();
                if(changed)receivedAt=now;
                bool visible=now-receivedAt<4&&!link.Done;
                peerNotice=link.Done?"Друг   "+Clock(link.Time):visible?"Друг на дистанции":"Ожидание второго ПК";
                if(visible){
                    var target=land.World(link.Peer);
                    peer.position=peer.gameObject.activeSelf?Vector3.Lerp(peer.position,target,Time.unscaledDeltaTime*13):target;
                    peer.rotation=Quaternion.Euler(0,(float)link.Yaw,0);
                }
                peer.gameObject.SetActive(visible&&link.Peer.Distance(race.Position)>.65);
            }catch(System.Net.Sockets.SocketException){peerNotice="Нет связи с другим ПК";peer.gameObject.SetActive(false);}
        }
    }
}
