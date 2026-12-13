using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace XunJiYiDa.Levels.Dig.XR.Tests
{
    public sealed class DigContinuousTests
    {
        [Test]
        public void SharedSoil_RemovesOnce_IndependentProgress_AndDoesNotClearOtherArtifacts()
        {
            var soil = new double[900];
            var grids = new DigSoilGrid[3];
            for (int a=0;a<3;a++)
            {
                var mask = new bool[900];
                for(int row=10;row<20;row++) for(int col=a*10;col<a*10+8;col++) mask[row*30+col]=true;
                grids[a]=new DigSoilGrid(30,30,.9,.5,mask,soil);
            }
            var rule=new DigChallengeRule(grids);rule.Begin();
            var sample=new DigBrushSample(-.35,0,.025,0,1,.048);
            rule.Step(.02,new[]{sample,sample,sample});
            sample=new DigBrushSample(-.347,0,.025,0,1,.048);
            rule.Step(.02,new[]{sample,sample,sample});
            Assert.That(soil[15*30+3],Is.EqualTo(.84).Within(1e-8),"共用盤同一步只能清一次，不能乘三。");
            grids[0].Brush(-.44,-.05,-.23,.05,.08,1);
            rule.Step(.02);
            Assert.IsTrue(rule.IsCompleted(0));
            Assert.That(grids[1].RevealedRatio,Is.Zero);
            Assert.That(grids[2].RevealedRatio,Is.Zero);
            Assert.That(soil[0],Is.EqualTo(1));
        }

        [Test]
        public void SourcePixelWeights_KeepSilhouetteAreaAndOriginalDistinctSoilSampleThreshold()
        {
            var grid=new DigSoilGrid(2,1,.2,.1,new[]{true,true});
            grid.SetAreaWeights(new[]{90,10},new[]{12,2});
            grid.Brush(-.051,0,-.049,0,.003,1);
            Assert.That(grid.RevealedRatio,Is.EqualTo(.9));
            Assert.IsTrue(grid.HasVisibleArtifactPixels(.2,12));
            Assert.IsFalse(grid.HasVisibleArtifactPixels(.2,13));
        }

        [Test]
        public void SixSafePositions_AreUniqueJitteredAndInsideTray_ForMultipleSeeds()
        {
            var scene=EditorSceneManager.OpenPreviewScene("Assets/Levels/Dig/XR/L_Dig_XR.unity");
            try
            {
                var layout=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<DigContinuousLayout>()).Single();
                var layouts=new System.Collections.Generic.HashSet<string>();
                for(int seed=1;seed<=8;seed++)
                {
                    layout.SetSeed(seed);var grids=layout.CreateGrids();
                    var slots=new System.Collections.Generic.HashSet<int>();
                    for(int a=0;a<3;a++)
                    {
                        var p=layout.Position(a)/DigContinuousLayout.MetresPerUIUnit;
                        int column=p.x < -210 ? 0 : p.x > 210 ? 2 : 1;
                        int row=p.y>0?0:1;
                        Assert.IsTrue(slots.Add(row*3+column));
                        Assert.That(Math.Abs(p.x-(column-1)*420),Is.LessThanOrEqualTo(35));
                        Assert.That(Math.Abs(p.y-(row==0?220:-220)),Is.LessThanOrEqualTo(30));
                        Assert.IsTrue(grids[0].SharesSoil(grids[a]));
                        Assert.That(grids[a].RevealedRatio,Is.Zero);
                    }
                    layouts.Add(string.Join(";",Enumerable.Range(0,3).Select(a=>layout.Position(a).ToString("F4"))));
                }
                Assert.That(layouts.Count,Is.EqualTo(8));
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }

        [Test]
        public void FifteenCentimeterModels_FitSafePositionsWithoutFalseDiagonalRejection()
        {
            var scene=EditorSceneManager.OpenPreviewScene("Assets/Levels/Dig/XR/L_Dig_XR.unity");
            try
            {
                var layout=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<DigContinuousLayout>()).Single();
                var config=new SerializedObject(layout);
                config.FindProperty("sizes").GetArrayElementAtIndex(0).vector2Value=new Vector2(.15f,.15f);
                config.ApplyModifiedPropertiesWithoutUndo();
                for(int seed=1;seed<=8;seed++){layout.SetSeed(seed);Assert.DoesNotThrow(()=>layout.CreateGrids());}
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }

        [Test]
        public void DifferentSilhouetteSizesAndRotations_AreConfiguredWithoutChangingCoreCode()
        {
            var scene=EditorSceneManager.OpenPreviewScene("Assets/Levels/Dig/XR/L_Dig_XR.unity");
            var mask=new Texture2D(32,32,TextureFormat.RGBA32,false);
            try
            {
                for(int y=0;y<32;y++)for(int x=0;x<32;x++)mask.SetPixel(x,y,(x-16)*(x-16)+(y-16)*(y-16)<200?Color.white:Color.clear);
                mask.Apply();
                var layout=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<DigContinuousLayout>()).Single();
                var settings=new SerializedObject(layout);
                settings.FindProperty("outlineMasks").GetArrayElementAtIndex(0).objectReferenceValue=mask;
                settings.FindProperty("sizes").GetArrayElementAtIndex(0).vector2Value=new Vector2(.08f,.12f);
                settings.FindProperty("rotations").GetArrayElementAtIndex(0).floatValue=35;
                settings.FindProperty("heights").GetArrayElementAtIndex(0).floatValue=.035f;
                settings.ApplyModifiedPropertiesWithoutUndo();
                var grids=layout.CreateGrids();
                Assert.That(grids[0].RevealedRatio,Is.Zero);
                var cell=Enumerable.Range(0,grids[0].CellCount).First(grids[0].IsArtifactCell);
                grids[0].SoilStorage[cell]=.3;
                Assert.That(grids[0].SurfaceHeight(cell),Is.GreaterThan(.038),"較高模型在20%露出前仍須覆土。");
                grids[0].ArtifactBounds(out double cx,out double cz,out _,out _);
                grids[0].Brush(cx-.1,cz,cx+.1,cz,.1,1);
                Assert.That(grids[0].RevealedRatio,Is.EqualTo(1));
                Assert.That(grids[1].RevealedRatio,Is.Zero);
            }
            finally{UnityEngine.Object.DestroyImmediate(mask);EditorSceneManager.ClosePreviewScene(scene);}
        }
    }
}
