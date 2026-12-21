using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Abyss.Core
{
    // Reject internally inconsistent runs, even if they came from a locally valid container.
    public static class SaveIntegrity
    {
        static void Expect(bool condition,string what)
        {
            if(!condition)throw new InvalidDataException("Проверка сохранения. "+what);
        }
        public static void Check(Profile owner)
        {
            Expect(owner!=null && Name(owner.id,80) && Name(owner.alias,24),"Имя профиля");
            Expect((owner.skins&1)==1 && (owner.skins&~31)==0,"Коллекция");
        }
        public static bool Name(string s,int max)=>!string.IsNullOrWhiteSpace(s) && s.Length<=max && !s.Any(char.IsControl);
        public static void Check(PlayerSettings o)
        {
            Expect(o!=null && o.keys!=null && o.keys.Length==PlayerSettings.Defaults.Length &&
                o.keys.All(k=>Name(k,32)) && o.keys.Distinct().Count()==o.keys.Length,"Назначения");
            Expect(o.microphone!=null && o.microphone.Length<=320,"Микрофон");
            foreach(float value in new[]{o.scale,o.sensitivity,o.fov,o.hud,o.shake,o.master,o.music,
                o.ambience,o.sfx,o.ui,o.chat,o.friends,o.radio})Expect(float.IsFinite(value),"Параметры");
        }
        public static void Check(SaveGameData data,Rules rules)
        {
            Expect(data?.version==SaveGameData.Version && data.savedUtc>0 && data.savedUtc<DateTime.MaxValue.Ticks,"Версия");
            var lobby=data.lobby;
            Expect(lobby!=null && Name(lobby.title,40) && lobby.limit>=1 && lobby.limit<=10 &&
                lobby.port>0 && lobby.port<=65535,"Настройки команды");
            var r=data.run;
            Expect(r!=null && r.level>0 && r.trips>=0 && r.nextId>0 && r.nextPlayer>0 && r.coins>=0,"Данные забега");
            var m=r.market;var s=r.store;
            Expect(m?.soup?.Length==3 && m.soupPrice?.Length==3 && m.price?.Length==5 &&
                m.vial?.Length==10 && m.ready?.Length==9 && m.preparing==null,"Повар и лавка");
            Expect(m.soup.All(k=>k>=0 && k<=rules.player.soup.stock) && m.soupPrice.All(k=>k>0) &&
                m.price.All(k=>k>0) && m.vial.All(k=>k>=-1 && k<5) && m.charm>=-1 && m.charm<3,"Ассортимент");
            Expect(s?.capacity?.Length==4 && s.supplies?.Length==30 && s.relics?.Length==10 &&
                s.arms!=null && s.floor!=null,"Хранилища");
            Expect(r.records!=null && r.records.Count>0,"Хост");
            var people=new HashSet<int>();
            var names=new HashSet<string>(StringComparer.Ordinal);
            var ids=new HashSet<int>();
            var souls=new HashSet<int>();
            void Inspect(Item it)
            {
                Expect(it!=null && it.id>0 && it.id<r.nextId && ids.Add(it.id),"Повтор или отсутствие предмета");
                int v=it.variant;
                if(it.kind!=Kind.Staff)Expect(it.weapon==null,"Тип предмета");
                switch(it.kind)
                {
                    case Kind.Staff:
                        var w=it.weapon;
                        Expect(w!=null && v>=-1 && v<=3 && w.rarity==v && (int)w.school<5 &&
                            w.level>=1 && w.level<=rules.staff.levels[rules.staff.levels.Length-1] &&
                            (!w.Cursed || w.level==1),"Параметры оружия");break;
                    case Kind.Relic:case Kind.Soup:Expect(v>=0 && v<3,"Предмет лавки");break;
                    case Kind.Potion:Expect(v>=0 && v<5,"Зелье");break;
                    case Kind.Soul:Expect(souls.Add(v) && r.records.Any(q=>q.id==v && q.hp==0),"Связь души");break;
                    default:throw new InvalidDataException("Неизвестный предмет на базе");
                }
            }
            foreach(var p in r.records)
            {
                Expect(p!=null && p.id>0 && p.id<r.nextPlayer && people.Add(p.id) &&
                    Name(p.profile,80) && names.Add(p.profile) && Name(p.name,24),"Игрок");
                Expect(p.skin>=0 && p.skin<=4 && p.team>=0 && p.team<=9 && p.seals>=0,"Облик, цвет и печати");
                Expect(p.upgrades?.Length==5 && p.upgrades.All(x=>x>=0),"Улучшения");
                var player=new PlayerState{record=p};
                Expect(double.IsFinite(p.hp) && p.hp>=0 && p.hp<=player.MaxHP(rules)+.0001 &&
                    float.IsFinite(p.stamina) && p.stamina>=0 && p.stamina<=player.MaxEnergy(rules)+.0001 &&
                    double.IsFinite(p.charge) && p.charge>=0 && p.charge<=1.00001,"Состояние персонажа");
                var bag=p.bag;
                Expect(bag?.slots?.Length==3 && bag.active>=0 && bag.active<3,"Размер инвентаря");
                foreach(var slot in bag.slots)
                {
                    Expect(slot?.items!=null && slot.Count<=rules.player.soup_stack,"Слот");
                    foreach(var item in slot.items)
                    {
                        Inspect(item);
                        Expect(!item.Special && (slot.Count==1 || item.kind==Kind.Soup &&
                            item.variant==slot.Top?.variant),"Стопка");
                    }
                }
                if(bag.carry!=null){Inspect(bag.carry);Expect(bag.carry.kind==Kind.Soul,"Переноска");}
            }
            foreach(var it in s.arms){Inspect(it);Expect(Simulation.IsForged(it),"Оружейная");}
            for(int i=0;i<4;i++)Expect(s.capacity[i]>=rules.player.locker.slots &&
                s.arms.Count(it=>it.weapon.rarity==i)<=s.capacity[i],"Вместимость оружейной");
            foreach(var it in s.supplies)if(it!=null){Inspect(it);Expect(it.Supply,"Полка припасов");}
            foreach(var it in s.relics)if(it!=null){Inspect(it);Expect(it.kind==Kind.Relic,"Полка реликвий");}
            foreach(var it in m.ready)if(it!=null){Inspect(it);Expect(it.kind==Kind.Soup,"Выдача");}
            if(s.press!=null){Inspect(s.press);Expect(Simulation.IsForged(s.press),"Пресс");}
            if(s.soul!=null){Inspect(s.soul);Expect(s.soul.kind==Kind.Soul,"Ящик");}
            foreach(var d in s.floor)
            {
                Expect(d!=null && d.p.Finite && d.velocity.Finite && float.IsFinite(d.wait) && float.IsFinite(d.yaw) &&
                    d.axis.Finite && d.ahead.Finite && d.spin.Finite && d.axis.Sqr<1.01f && d.ahead.Sqr<1.01f,"Предмет на полу");
                Inspect(d.item);
            }
        }
    }
}
