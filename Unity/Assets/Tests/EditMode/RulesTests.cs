using System;
using System.IO;
using System.Linq;
using Abyss.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using Settings=Abyss.Core.PlayerSettings;

namespace Abyss.Tests
{
    [TestFixture]
    public sealed class RulesTests
    {
        ArtBank art;
        Rules rules;
        Simulation s;
        PlayerState p;
        Profile owner;

        [OneTimeSetUp]
        public void ReadCollection()
        {
            art=Resources.Load<ArtBank>("Collection");
            Assert.That(art,Is.Not.Null,"Сначала нужно выполнить Prepare");
            art.Initialise();
            rules=Rules.Load(art.Table);
        }

        [SetUp]
        public void StartRun()
        {
            owner=new Profile{id="editor",alias="Искатель"};
            s=new Simulation(rules);
            s.New("Ночная смена",10,72,owner);
            p=s.Players[0];
        }

        [Test]
        public void CatalogContainsUsableModelsAndClips()
        {
            Assert.That(art.modules.Length,Is.GreaterThanOrEqualTo(115));
            Assert.That(art.modules.Where(o=>o).Select(o=>o.name).Distinct().Count(),Is.EqualTo(art.modules.Length));
            Assert.That(art.clips.All(c=>c && c.length>0),Is.True);
            Assert.That(art.clips.Length,Is.EqualTo(art.clipIds.Length));
            foreach(string key in new[]{"Hall","Lift","Closet","StarWell","StaffStarter","Mouse","Jester","Drummer",
                "Bear","Hare","Elephant","ShaftBay","PalmL","PalmR","Skin1","Skin2","Skin3","Skin4"})
                Assert.That(art.Contains(key),Is.True,key);
            foreach(var model in art.modules)
            foreach(var renderer in model.GetComponentsInChildren<Renderer>(true))
            foreach(var material in renderer.sharedMaterials)
                Assert.That(material && material.shader,Is.True,model.name+"/"+renderer.name);
            Assert.That(art.insignia.width,Is.GreaterThanOrEqualTo(256));
            Assert.That(art.insignia.height,Is.EqualTo(art.insignia.width));
            Assert.That(EditorBuildSettings.scenes.Where(c=>c.enabled).Select(c=>Path.GetFileNameWithoutExtension(c.path)),
                Is.EqualTo(new[]{"Boot","Tavern","Factory","Shaft"}));
        }

        [Test]
        public void OfficialRecordingsRetainGainAndRate()
        {
            foreach(string key in new[]{"closet","crush","refuse","departure","return"})
            {
                string file="Assets/Resources/Sound/"+key+".wav";
                var importer=AssetImporter.GetAtPath(file) as AudioImporter;
                Assert.That(importer,Is.Not.Null,file);
                Assert.That(importer.forceToMono,Is.False);
                Assert.That(importer.defaultSampleSettings.compressionFormat,Is.EqualTo(AudioCompressionFormat.PCM));
                var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(file);
                Assert.That(clip.channels,Is.EqualTo(2),key);
                Assert.That(clip.frequency,Is.EqualTo(48000),key);
            }
        }

        [TestCase(School.Heal)]
        [TestCase(School.Fire)]
        [TestCase(School.Frost)]
        [TestCase(School.Poison)]
        [TestCase(School.Rage)]
        public void WeaponPowerAtAllFourRarities(School school)
        {
            for(int tier=0;tier<4;tier++)
            {
                var item=s.Run.New(Kind.Staff,tier,school);
                Assert.That(art.Contains(ItemView.Key(item)),Is.True);
                foreach(int level in new[]{1,9,10,19,20,29,30})
                {
                    item.weapon.level=level;
                    var shot=new Shot(rules,item.weapon);
                    double raw=new[]{20,30,45,80}[tier]*(1+(level-1)*.02);
                    double factor=school==School.Heal?.3+.1*tier:
                        school!=School.Rage?1:level<10?1.6:level<30?1.75:1.9;
                    Assert.That(shot.Direct,Is.EqualTo(raw*factor).Within(.00005));
                    Assert.That(shot.Interval,Is.EqualTo(1.2-.2*tier).Within(.00001));
                    Assert.That(shot.Prepare,Is.EqualTo(school==School.Fire?1d/3:shot.Interval/4).Within(.00001));
                    Assert.That(shot.Unlocked,Is.EqualTo(level>=20));
                    Assert.That(shot.Master,Is.EqualTo(level==30));
                }
            }
        }

        [TestCase(30),TestCase(60),TestCase(120)]
        public void JumpStaminaAndCameraUseRealTime(int fps)
        {
            s.Command(p.Id,new Intent{forward=1,down=Buttons.Jump});
            var origin=p.p;
            float peak=0;
            for(int i=1;i<=fps;i++)
            {
                s.Advance(1d/fps);
                peak=Math.Max(peak,p.p.y);
            }
            Assert.That(V.Planar(origin,p.p),Is.EqualTo(rules.player.walk_m_s).Within(.001));
            Assert.That(peak,Is.EqualTo(1).Within(.003));
            Assert.That(p.record.stamina,Is.EqualTo(90).Within(.001));
            foreach(bool behind in new[]{true,false})
            foreach(double hold in new[]{.29,.3,.4,.55,.72})
            {
                var v=new CameraSwitch();v.Reset(behind);v.Press(1);
                for(int i=1;i<fps*hold;i++)
                {
                    v.Update(1+(double)i/fps);
                    if(behind)Assert.That(v.distance,Is.EqualTo(1));
                }
                v.Update(1+hold);
                Assert.That(v.front,Is.EqualTo(hold>=.3));
                v.Release(1+hold);v.Update(1.25+hold);
                Assert.That(v.back,Is.EqualTo(hold<.3?!behind:behind));
                Assert.That(v.orbit,Is.Zero);
            }
        }

        [Test]
        public void PurchaseCostsExactlyOnceAndRaisesFuturePrices()
        {
            var target=s.StationPoint(ActionId.Bottle,4);
            p.Warp(target.WithY(0)-V.Right*1.65f,0);
            V aim=target-p.Eye(rules);
            var order=new Intent{yaw=aim.Heading,pitch=aim.Pitch,down=Buttons.Interact,held=Buttons.Interact};
            int variant=s.Shop.vial[4],price=s.Shop.price[variant],wallet=s.Run.coins;
            s.Command(p.Id,order);
            s.Advance(.64);
            Assert.That(p.Held?.kind,Is.EqualTo(Kind.Potion));
            Assert.That(s.Shop.vial[4],Is.EqualTo(-1));
            Assert.That(s.Run.coins,Is.EqualTo(wallet-price));
            Assert.That(s.Shop.price[variant],Is.EqualTo(price+5));
            int serial=p.Held.id;
            s.Command(p.Id,order);s.Advance(.32);
            Assert.That(s.Run.coins,Is.EqualTo(wallet-price));
            Assert.That(p.Held.id,Is.EqualTo(serial));
        }

        [Test]
        public void OnlyOnePlayerCanPickUpOnePhysicalItem()
        {
            var ally=s.Join(new Profile{id="guest"});
            p.Warp(new V(-.45f,0,0),0);ally.Warp(new V(.45f,0,0),0);
            var gift=s.Run.New(Kind.Potion,3);
            var d=s.Scatter(gift,new V(0,.15f,1.15f),staticItem:true);
            foreach(var q in s.Players)
            {
                V aim=d.p-q.Eye(rules);
                s.Command(q.Id,new Intent{yaw=aim.Heading,pitch=aim.Pitch,down=Buttons.Interact});
            }
            s.Advance(.33);
            Assert.That(s.Players.Count(q=>q.Held?.id==gift.id),Is.EqualTo(1));
            Assert.That(s.FindDrop(gift.id),Is.Null);
            SaveIntegrity.Check(s.state.game,rules);
        }

        [Test]
        public void LateDeathsAreIncludedInSealAllocation()
        {
            for(int i=1;i<10;i++)s.Join(new Profile{id="guest"+i});
            var dice=new Dice(613);
            for(int i=0;i<10;i++)
            {
                s.Players[i].record.hp=i%2==0?0:100;
                s.Players[i].merit=i<8?10:0;
            }
            Assert.That(s.SealCount(1,10),Is.EqualTo(25));
            Assert.That(SealShares.Assign(s.Players,25,.1,ref dice),Is.False);
            Assert.That(s.Players.Sum(q=>q.reward),Is.EqualTo(25));
            Assert.That(s.Players.Take(8).All(q=>q.reward>=3),Is.True);
            Assert.That(s.Players.Skip(8).Sum(q=>q.reward),Is.Zero);
            foreach(var q in s.Players)q.merit=0;
            Assert.That(SealShares.Assign(s.Players,25,.1,ref dice),Is.True);
            Assert.That(s.Players.Count(q=>q.reward==3),Is.EqualTo(5));
        }

        [Test]
        public void ShaderDefaultsUpgradeOnlyLegacyOptions()
        {
            var old=new Settings{shaderVersion=0,width=1600,master=.21f,roughness=false,motionBlur=true,grain=3};
            old.Validate();
            Assert.That(old.width,Is.EqualTo(1600));
            Assert.That(old.master,Is.EqualTo(.21f));
            Assert.That(old.roughness && old.relief && old.colorGrade && old.aberration,Is.True);
            Assert.That(old.ssao && old.detailMaps && old.contactShadows && old.heightFog && old.lightCookies,Is.True);
            Assert.That(old.motionBlur || old.dither || old.lens || old.steppedLight || old.posterize || old.interference,Is.False);
            Assert.That(old.grain,Is.EqualTo(1));
            Assert.That(old.pixelation,Is.EqualTo(1));
            old.ssao=false;
            old.Validate();
            Assert.That(old.ssao,Is.False);
            old.RecommendedShaders();
            Assert.That(old.ssao,Is.True);
            Assert.That(old.master,Is.EqualTo(.21f));
        }

        [Test]
        public void ShaderChoicesSurvivePresetsAndReload()
        {
            var files=new GameFiles(Path.Combine(Application.dataPath,"../Temp/Cases",Guid.NewGuid().ToString("N")),rules);
            var options=new Settings();
            Assert.That(options.matteMaterials,Is.True);
            foreach(bool enabled in new[]{false,true})
            {
                options.matteMaterials=enabled;
                options.ssao=options.detailMaps=options.heightFog=options.contactShadows=options.lightCookies=enabled;
                options.bloom=options.shafts=options.vignette=options.relief=options.roughness=enabled;
                options.motionBlur=options.interference=options.aberration=options.lens=enabled;
                options.dither=options.posterize=options.steppedLight=options.colorGrade=enabled;
                options.grain=enabled?5:-1;options.pixelation=enabled?-2:4;
                options.Validate();
                for(int tier=0;tier<4;tier++)
                {
                    options.Preset(tier);
                    options.Validate();
                    Assert.That(options.matteMaterials,Is.EqualTo(enabled));
                    Assert.That(options.bloom,Is.EqualTo(enabled));
                    Assert.That(new[]{options.ssao,options.detailMaps,options.heightFog,options.contactShadows,options.lightCookies},
                        Is.All.EqualTo(enabled));
                    Assert.That(options.grain,Is.EqualTo(enabled?3:0));
                    Assert.That(options.pixelation,Is.EqualTo(enabled?0:3));
                }
                var previous=JsonUtility.ToJson(options);
                files.Write(options);
                options=files.ReadOptions().value;
                Assert.That(JsonUtility.ToJson(options),Is.EqualTo(previous));
                Assert.That(options.matteMaterials,Is.EqualTo(enabled));
            }
        }

        [Test]
        public void SaveSlotsRecoverIndependentlyAndRestoreItemIdentity()
        {
            string root=Path.Combine(Application.dataPath,"../Temp/Cases",Guid.NewGuid().ToString("N"));
            var files=new GameFiles(root,rules);
            int balance=s.Run.coins,id=p.Held.id;
            files.Write(owner);
            var opts=new Settings();opts.Bind(8,"E");files.Write(opts);
            for(int i=0;i<3;i++)files.Write(i,s.state.game);
            s.Coins(30);s.Save();files.Write(1,s.state.game);
            File.WriteAllText(files.SlotPath(1),"прерванная запись");
            var recovered=files.Open(1);
            Assert.That(recovered.status,Is.EqualTo(FileStatus.Recovered));
            Assert.That(recovered.value.run.coins,Is.EqualTo(balance));
            Assert.That(files.Open(0).Available && files.Open(2).Available,Is.True);
            var read=files.ReadOptions().value;
            Assert.That(read.keys[8],Is.EqualTo("E"));
            Assert.That(read.keys[4],Is.EqualTo("V"));
            s.Load(recovered.value,files.ReadProfile().value);
            Assert.That(s.Players[0].Held.id,Is.EqualTo(id));
            s.Store.arms.Add(s.Players[0].Held);
            Assert.Throws<InvalidDataException>(()=>SaveIntegrity.Check(s.state.game,rules));
        }
    }
}
