using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TrackingNIU;
using TrackingNIU.XR;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace XunJiYiDa.Levels.Dig.XR.PlayMode.Tests
{
#if UNITY_EDITOR
    /// <summary>使用真實模擬器、Input System 握把與 XRI 選取；不直接寫土量或餵 RecordContact。</summary>
    public sealed class DigXRInputTests
    {
        DigXRFlow flow;
        BrushTool tool;
        XRGrabbable item;
        DigXRBrushSurface[] zones;
        XRInteractionSimulator simulator;
        XRBaseInteractor right;
        Keyboard keyboard;
        Mouse testMouse;
        InputDevice[] suspendedDevices;
        InputSettings originalInputSettings, testInputSettings;
        HideFlags originalSettingsFlags;
        bool pointModeBeforeGrab;
        TargetedDevices targetBeforeGrab;
        float previousCaptureDelta;
        Vector3 controllerOffset, tipOffset;
        static readonly FieldInfo PoseField = typeof(XRInteractionSimulator).GetField("m_RightControllerState", BindingFlags.Instance | BindingFlags.NonPublic);

        [UnitySetUp]
        public IEnumerator Load()
        {
            // 原生模擬器按鍵位移使用render delta；全套測試匯入卡頓不能變成0.2m追蹤瞬移。
            // 固定測試的輸入取樣步長，結束還原；不調整遊戲速度、效率或MaxStrokeDistance。
            previousCaptureDelta=Time.captureDeltaTime;
            Time.captureDeltaTime=Time.fixedDeltaTime;
            // 無焦點的 Test Runner 會停用鍵盤。只替換記憶體中的測試副本，原設定資產不更動。
            originalInputSettings = InputSystem.settings;
            originalSettingsFlags = originalInputSettings.hideFlags;
            // InputManager 換設定時會銷毀 HideAndDontSave 的預設設定，須暫時保留它供還原。
            originalInputSettings.hideFlags = HideFlags.DontUnloadUnusedAsset;
            testInputSettings = Object.Instantiate(originalInputSettings);
            testInputSettings.hideFlags = HideFlags.HideAndDontSave;
            testInputSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            testInputSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = testInputSettings;
            // 背景測試只接收自己的虛擬輸入，避免使用者在其他視窗移動滑鼠改變模擬器姿態。
            suspendedDevices=InputSystem.devices.Where(d=>d.enabled&&(d is Keyboard||d is Mouse||d is Gamepad)).ToArray();
            foreach(var device in suspendedDevices)InputSystem.DisableDevice(device);
            testMouse=InputSystem.AddDevice<Mouse>("DigTestMouse");
            CloseSession(); Time.timeScale = 1;
            if (MRCore.Instance != null) Object.Destroy(MRCore.Instance.gameObject);
            yield return null;
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Levels/Dig/XR/L_Dig_XR.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; yield return null;
            var roots = SceneManager.GetActiveScene().GetRootGameObjects();
            flow = roots.SelectMany(root => root.GetComponentsInChildren<DigXRFlow>()).Single();
            tool = roots.SelectMany(root => root.GetComponentsInChildren<BrushTool>()).Single();
            item = tool.GetComponent<XRGrabbable>();
            zones = roots.SelectMany(root => root.GetComponentsInChildren<DigXRBrushSurface>()).OrderBy(zone => zone.name).ToArray();
            for (int i = 0; i < 30 && XRInteractionSimulator.instance == null; i++) yield return null;
            simulator = XRInteractionSimulator.instance;
            Assert.IsNotNull(simulator);
            Assert.IsTrue(simulator.isActiveAndEnabled, "Test Runner 可能先建立套件模擬器，以實際元件為準。");
            keyboard = InputSystem.AddDevice<Keyboard>("DigTestKeyboard");
            // 保留模擬器預設FPS＋右手，驗證遊戲自己在持握時切換；不能由fixture預先代辦。
            right = MRCore.Instance.GetComponentsInChildren<NearFarInteractor>(true).Single(interactor =>
                interactor.transform.GetComponentsInParent<Transform>(true).Any(parent => parent.name.Contains("Right")));
            float deadline = Time.realtimeSinceStartup + 5;
            while (!right.isActiveAndEnabled && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(right.isActiveAndEnabled, "右手未啟用；模擬器狀態=" + simulator.currentState.deviceMode +
                "; devices=" + string.Join(",", InputSystem.devices.Select(device => device.name + ":" + device.enabled)));
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            var initialState = (XRSimulatedControllerState)PoseField.GetValue(simulator);
            controllerOffset = right.transform.position - MRCore.Instance.Head.parent.TransformPoint(initialState.devicePosition);
            Assert.IsTrue(flow.BeginPlay());
            SetControllerPosition(item.transform.position);
            deadline = Time.realtimeSinceStartup + 2;
            while (Vector3.Distance(item.transform.position, right.transform.position) > .025f && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            pointModeBeforeGrab=simulator.usePointAndClick;
            targetBeforeGrab=simulator.currentState.targetedDeviceInput;
            Keys(Key.G);
            deadline = Time.realtimeSinceStartup + 2;
            while (!item.IsHeld && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(item.IsHeld, "G 必須經模擬器 grip → XRI 選取實際拿到刷子；狀態=" + flow.Rule.State +
                "; 距離=" + Vector3.Distance(item.transform.position, right.transform.position) + "; 鍵盤=" + keyboard.enabled);
            Assert.AreSame(right, tool.Holder);
            Assert.IsTrue(tool.GetComponent<DigXRBrushFeedback>().Held);
            Assert.IsFalse(simulator.usePointAndClick,"持刷時需停止滑鼠自動轉向，不能只在測試關閉它。");
            // 抓取有0.15秒Attach Ease In。過早快取偏移會把尚在靠攏的刷子誤當固定姿態，
            // 產生約8mm水平與數mm垂直誤差，遠端／高度邊界測試因此測到錯誤位置。
            yield return new WaitForSeconds(item.Interactable.attachEaseInTime + .05f);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            initialState = (XRSimulatedControllerState)PoseField.GetValue(simulator);
            Assert.That(simulator.currentState.targetedDeviceInput,Is.EqualTo(TargetedDevices.RightDevice),"持握時必須退出FPS，只控制實際持握的右手。");
            controllerOffset = right.transform.position - MRCore.Instance.Head.parent.TransformPoint(initialState.devicePosition);
            tipOffset = tool.Tip.position - right.transform.position;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (keyboard != null && keyboard.added) { Keys(); InputSystem.RemoveDevice(keyboard); }
            if(testMouse!=null&&testMouse.added)InputSystem.RemoveDevice(testMouse);
            if(suspendedDevices!=null)foreach(var device in suspendedDevices)if(device.added)InputSystem.EnableDevice(device);
            if (originalInputSettings != null)
            {
                InputSystem.settings = originalInputSettings;
                originalInputSettings.hideFlags = originalSettingsFlags;
            }
            if (testInputSettings != null) Object.Destroy(testInputSettings);
            if (flow != null) flow.enabled = false;
            CloseSession(); Time.timeScale = 1;
            if (MRCore.Instance != null) Object.Destroy(MRCore.Instance.gameObject);
            Time.captureDeltaTime=previousCaptureDelta;
            yield return null;
        }

        static void CloseSession()
        {
            if (!LevelSession.IsActive) return;
            if (!LevelSession.HasReported) LevelSession.Report(new LevelResult { Cleared = false });
            LevelSession.Exit();
        }

        void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        IEnumerator PutDownBrush()
        {
            Keys();
            for (int i = 0; i < 3; i++) yield return null;
            Keys(Key.G);
            for (int i = 0; i < 3; i++) yield return null;
            Keys();
            for (int i = 0; i < 3; i++) yield return null;
        }

        [UnityTest]
        public IEnumerator NormalKeyboardBrushing_RemainsSafe_WithoutReset()
        {
            Keys();
            for (int i = 0; i < 10; i++) { Tip(0, -.04f, 0, .048f); yield return new WaitForFixedUpdate(); }
            double before = Soil(0).Sum();
            int direction = 1;
            double fastest = 0;
            Keys(Key.D);
            for (int i = 0; i < 300; i++)
            {
                float x = zones[0].transform.InverseTransformPoint(tool.Tip.position).x - zones[0].Layout.Position(0).x;
                int next = x > .035f ? -1 : x < -.035f ? 1 : direction;
                if (next != direction) { direction = next; Keys(direction > 0 ? Key.D : Key.A); }
                yield return new WaitForFixedUpdate();
                fastest = System.Math.Max(fastest, flow.Rule.GetAverageSpeed(0));
                Assert.IsFalse(flow.Rule.IsWarning(0), "普通WASD不能被誤當快刷。");
            }
            Keys();
            Assert.That(Soil(0).Sum(), Is.LessThan(before));
            Assert.That(fastest, Is.LessThan(new DigBrushSettings().FastSpeed));
            Assert.That(flow.Rule.DamageCount, Is.Zero);
            Assert.IsTrue(item.IsHeld);
        }

        [UnityTest]
        public IEnumerator HeldBrush_WithoutReset_CannotPassThroughPitBottom()
        {
            Keys();
            var head = tool.Tip.GetComponentInChildren<BoxCollider>();
            var handle = tool.GetComponent<BoxCollider>();
            var floor = zones[0].GetComponentsInChildren<BoxCollider>().Single(c => !c.isTrigger);
            var eulerField = typeof(XRInteractionSimulator).GetField("m_RightControllerEuler", BindingFlags.Instance | BindingFlags.NonPublic);
            var initialEuler = (Vector3)eulerField.GetValue(simulator);
            foreach (float angle in new[] { 0f, -60f, 60f })
            {
                Keys();
                var euler = initialEuler + new Vector3(angle, 0, 0);
                var state = (XRSimulatedControllerState)PoseField.GetValue(simulator);
                state.deviceRotation = Quaternion.Euler(euler);
                PoseField.SetValue(simulator, state);
                eulerField.SetValue(simulator, euler);
                SurfaceTip(0, 0, 0, .15f);
                for (int i = 0; i < 15; i++) yield return new WaitForFixedUpdate();
                Keys(Key.Q);
                for (int i = 0; i < 75; i++)
                {
                    yield return new WaitForFixedUpdate();
                    Assert.That(Mathf.Min(head.bounds.min.y, handle.bounds.min.y), Is.GreaterThanOrEqualTo(floor.bounds.max.y - .002f),
                        $"未按R傾角{angle}向下移動第{i}步：刷頭={head.bounds.min.y:F4}，刷柄={handle.bounds.min.y:F4}，底面={floor.bounds.max.y:F4}，持握={item.IsHeld}");
                }
            }
            Assert.IsTrue(item.IsHeld);
            Keys();
        }

        [UnityTest]
        public IEnumerator TapGrip_KeepsBrushHeldUntilSecondTap_ThenRestoresInputMode()
        {
            Keys();
            for (int i = 0; i < 12; i++) yield return null;
            Assert.IsTrue(item.IsHeld, "放開實體握把鍵後仍應保持拿著刷子。");
            Assert.That(((XRBaseInputInteractor)right).selectActionTrigger, Is.EqualTo(XRBaseInputInteractor.InputTriggerType.Toggle));
            yield return PutDownBrush();
            Assert.IsFalse(item.IsHeld, "第二次按握把鍵才放下刷子。");
            Assert.That(((XRBaseInputInteractor)right).selectActionTrigger, Is.EqualTo(XRBaseInputInteractor.InputTriggerType.StateChange));
            Assert.That(simulator.usePointAndClick, Is.EqualTo(pointModeBeforeGrab));
        }
        void SetControllerPosition(Vector3 worldPosition)
        {
            // 僅替模擬器設定追蹤姿態；其後仍由模擬器產生裝置事件、XRI 移動工具。
            var state = (XRSimulatedControllerState)PoseField.GetValue(simulator);
            state.devicePosition = MRCore.Instance.Head.parent.InverseTransformPoint(worldPosition - controllerOffset);
            PoseField.SetValue(simulator, state);
        }
        void SurfaceTip(int zone, float x, float z, float height)
        {
            // 在遊戲自身的持刷模式下，以抓取穩定後的實際偏移發出追蹤姿態。
            // 只改模擬器輸入，仍由XRI及Rigidbody移動工具，不直接寫工具或規則。
            SetControllerPosition(zones[0].transform.TransformPoint(new Vector3(x, height, z))-tipOffset);
        }
        void Tip(int artifact, float x, float z, float height)
        {
            var position = zones[0].Layout.Position(artifact);
            SurfaceTip(0, x + position.x, z + position.y, height);
        }
        double[] Soil(int zone) => Enumerable.Range(0, zones[zone].Grid.CellCount).Select(i => zones[zone].Grid.GetSoil(i)).ToArray();

        [UnityTest]
        public IEnumerator PoseMapping_UsesStableRealTipAndControllerTrackingCoordinates()
        {
            float maximumError=0;
            foreach(var target in new[]{new Vector3(-.405f,.048f,-.234f),new Vector3(0,.048f,0),new Vector3(.405f,.048f,.234f),new Vector3(-.47f,.048f,0)})
            {
                SurfaceTip(0,target.x,target.z,target.y);
                for(int step=0;step<20;step++)yield return new WaitForFixedUpdate();
                var state=(XRSimulatedControllerState)PoseField.GetValue(simulator);
                var actual=zones[0].transform.InverseTransformPoint(tool.Tip.position);
                maximumError=Mathf.Max(maximumError,Vector3.Distance(actual,target));
                TestContext.WriteLine($"目標={target:F5}，實際={actual:F5}，偏差={actual-target:F5}，原偏移={tipOffset:F5}，現偏移={tool.Tip.position-right.transform.position:F5}，控制器偏差={right.transform.position-MRCore.Instance.Head.parent.TransformPoint(state.devicePosition)-controllerOffset:F5}，控制器旋轉={right.transform.eulerAngles:F3}，刷子旋轉={tool.transform.eulerAngles:F3}，state旋轉={state.deviceRotation}，接觸={zones[0].AcceptedContacts}/{zones[0].ReceivedContacts}");
            }
            Assert.That(maximumError,Is.LessThan(.001f),"各位置實際刷毛誤差須小於1mm，不以手把目標替代刷毛量測。");
        }

        [UnityTest]
        public IEnumerator SurfaceCoverage_LeftMiddleRightUpperLowerAndCorners_UseActualBrush()
        {
            foreach (var surface in zones)
            {
                int zone = System.Array.IndexOf(zones, surface);
                foreach (float nz in new[] { -.9f, 0, .9f })
                foreach (float nx in new[] { -.9f, 0, .9f })
                {
                    float x = (float)surface.Grid.Width * .5f * nx, z = (float)surface.Grid.Depth * .5f * nz;
                    int col = Mathf.Clamp(Mathf.FloorToInt((nx * .5f + .5f) * surface.Grid.Columns), 0, surface.Grid.Columns - 1);
                    int row = Mathf.Clamp(Mathf.FloorToInt((nz * .5f + .5f) * surface.Grid.Rows), 0, surface.Grid.Rows - 1);
                    int index = row * surface.Grid.Columns + col;
                    for(int i=0;i<4;i++){SurfaceTip(zone,x,z,.048f);yield return new WaitForFixedUpdate();}
                    int received=surface.ReceivedContacts, accepted=surface.AcceptedContacts;
                    double before=surface.Grid.GetSoil(index);
                    for(int i=0;i<18;i++){SurfaceTip(zone,x+Mathf.Sin(i*.5f)*.006f,z,.048f);yield return new WaitForFixedUpdate();}
                    string trace=$"{surface.name} X={x:F3} Z={z:F3} 土={before:F2}->{surface.Grid.GetSoil(index):F2} 回報={surface.ReceivedContacts-received} 接受={surface.AcceptedContacts-accepted}";
                    TestContext.WriteLine(trace);
                    Assert.That(surface.Grid.GetSoil(index), Is.LessThan(before), trace);
                }
            }
        }

        [UnityTest]
        public IEnumerator EntireTrayRaster_EveryCellReceivesRealSweptContact_AtFixedHeight()
        {
            var grid = zones[0].Grid;
            float left = -(float)grid.Width / 2 + (float)grid.Width / grid.Columns / 2;
            float rightEdge = -left;
            int rows = Mathf.CeilToInt((float)grid.Depth / (tool.Radius * 1.45f));
            // 第一接觸依法不清土。先確認真實刷毛已到起點，再開始掃線；不能把飛入盤面的瞬移當成首段。
            float firstZ=-(float)grid.Depth/2+tool.Radius/2;
            for(int step=0;step<12;step++){SurfaceTip(0,left,firstZ,.048f);yield return new WaitForFixedUpdate();}
            Assert.That(Vector3.Distance(zones[0].transform.InverseTransformPoint(tool.Tip.position),new Vector3(left,.048f,firstZ)),Is.LessThan(.001f));
            // 診斷已證實：尚未開始掃描，抓取靠攏過程在62.57mm懸空高度有一次正確拒絕。
            // 以實際48mm起點為測量起點；保留每一列零高度拒絕及全9472格皆須清到的標準。
            int initialRejected = zones[0].HeightRejectedContacts;
            for (int row = 0; row <= rows; row++)
            {
                float z = Mathf.Lerp(-(float)grid.Depth / 2 + tool.Radius / 2, (float)grid.Depth / 2 - tool.Radius / 2, (float)row / rows);
                // 快速單遍掃描用於全格覆蓋，避免慢速重疊已先成功結算而停止工具；正常效率另有長刷回歸。
                for (float distance = 0; distance <= rightEdge - left + 2 * Time.fixedDeltaTime; distance += 2 * Time.fixedDeltaTime)
                {
                    float x = Mathf.Clamp(row % 2 == 0 ? left + distance : rightEdge - distance, left, rightEdge);
                    SurfaceTip(0, x, z, .048f);
                    yield return new WaitForFixedUpdate();
                }
                // 追蹤事件、XRI與Kinematic剛體各有更新階段，折返前核對實際刷毛已到端點。
                float end = row % 2 == 0 ? rightEdge : left;
                for(int settle=0;settle<20;settle++)
                {
                    SurfaceTip(0,end,z,.048f); yield return new WaitForFixedUpdate();
                    if(settle>=2&&Vector3.Distance(zones[0].transform.InverseTransformPoint(tool.Tip.position),new Vector3(end,.048f,z))<.0005f)break;
                }
                var actual = zones[0].transform.InverseTransformPoint(tool.Tip.position);
                Assert.That(Mathf.Abs(actual.x-end),Is.LessThan(.001f),$"第{row}列追蹤端點不一致，目標={end}實際={actual}，狀態={flow.Rule.State}，剩餘={flow.Rule.RemainingTime}，完成={flow.Rule.FoundCount}，損傷={flow.Rule.DamageCount}");
                Assert.That(zones[0].HeightRejectedContacts - initialRejected, Is.Zero, $"第{row}列正常高度清刷遭拒絕");
            }
            var untouched = Enumerable.Range(0, grid.CellCount).Where(i => grid.GetSoil(i) >= 1 - 1e-8).ToArray();
            TestContext.WriteLine($"全盤格數={grid.CellCount}，未刷到={untouched.Length}，回報={zones[0].ReceivedContacts}，接受={zones[0].AcceptedContacts}，損傷={flow.Rule.DamageCount}，剩餘={flow.Rule.RemainingTime:F2}");
            Assert.IsEmpty(untouched, "每一格都必須由真實刷頭掃線清土，不能只採樣九點。前十格=" + string.Join(",", untouched.Take(10)));
            Assert.That(zones[0].HeightRejectedContacts - initialRejected, Is.Zero);
            Assert.That(flow.Rule.State, Is.EqualTo(DigChallengeState.Playing));
        }

        [UnityTest]
        public IEnumerator DifferentModelSizes_DoNotMoveTipOrChangeCoreCollision_AndStillBrush()
        {
            var slots = SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<DigModelSlot>()).ToArray();
            var tipLocal = tool.Tip.localPosition;
            var grip = item.GetComponent<BoxCollider>();
            var gripSize = grip.size;
            for (int variant = 0; variant < 2; variant++)
            {
                var source = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Levels/Dig/XR/Tests/PlayMode/Fixtures/" + (variant == 0 ? "WideSphere" : "TallCube") + ".prefab");
                Assert.IsNotNull(source);
                foreach (var slot in slots) slot.SetModel(source);
                yield return null;
                Assert.That(tool.Tip.localPosition, Is.EqualTo(tipLocal));
                Assert.That(grip.size, Is.EqualTo(gripSize));
                foreach (var slot in slots)
                {
                    Assert.IsNotNull(slot.Instance);
                    Assert.IsTrue(slot.Instance.GetComponentsInChildren<Collider>(true).All(c => !c.enabled));
                    Assert.IsTrue(slot.Instance.GetComponentsInChildren<Rigidbody>(true).All(b => b.isKinematic && !b.detectCollisions));
                }
                var brushRenderer=tool.GetComponentInChildren<DigModelSlot>().Instance.GetComponentInChildren<Renderer>();
                var heldBlock=new MaterialPropertyBlock();brushRenderer.GetPropertyBlock(heldBlock);
                Assert.That(heldBlock.GetColor("_BaseColor"),Is.EqualTo(new Color(.45f,.85f,.65f)),"替換模型後持握回饋仍存在。");
                var grid = zones[0].Grid;
                double before = Soil(0).Sum();
                for (int step = 0; step < 45; step++)
                {
                    SurfaceTip(0, -.35f + step * .003f, variant == 0 ? 0 : .06f, .048f);
                    yield return new WaitForFixedUpdate();
                }
                Assert.That(Soil(0).Sum(), Is.LessThan(before));
                Assert.IsTrue(item.IsHeld);
            }
        }

        [UnityTest]
        public IEnumerator FarGrab_PutsBrushInHand_AndCanBrushAllNineRegions()
        {
            yield return PutDownBrush();
            for(int i=0;i<35;i++)yield return new WaitForFixedUpdate();
            var home=item.transform.position;
            SetControllerPosition(home-right.transform.forward*.4f);
            var screen=MRCore.Instance.Camera.WorldToScreenPoint(home);
            InputSystem.QueueStateEvent(testMouse,new MouseState{position=new Vector2(screen.x,screen.y)});
            for(int i=0;i<10;i++)yield return new WaitForFixedUpdate();
            Keys(Key.G);
            float deadline=Time.realtimeSinceStartup+3;
            while(!item.IsHeld&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.IsTrue(item.IsHeld,"射線G必須抓到刷子。");
            yield return new WaitForSeconds(.3f);
            float distance=Vector3.Distance(item.transform.position,right.transform.position);
            TestContext.WriteLine($"遠抓後刷柄與手距離={distance:F4}，模式={item.Interactable.farAttachMode}，attach偏移={right.GetComponent<UnityEngine.XR.Interaction.Toolkit.Attachment.InteractionAttachController>()?.hasOffset}");
            var attach=right.GetAttachTransform(item.Interactable);
            Assert.That(Vector3.Distance(item.Interactable.attachTransform.position,attach.position),Is.LessThan(.02f),"獨立GripPoint須對齊XRI實際抓取錨點，不能以控制器Aim原點誤當握柄位置。");
            Assert.IsFalse(right.GetComponent<UnityEngine.XR.Interaction.Toolkit.Attachment.InteractionAttachController>().hasOffset,"不能保留遠端附著與距離倍率。");
            var state=(XRSimulatedControllerState)PoseField.GetValue(simulator);
            controllerOffset=right.transform.position-MRCore.Instance.Head.parent.TransformPoint(state.devicePosition);
            tipOffset=tool.Tip.position-right.transform.position;
            foreach(float z in new[]{-.23f,0,.23f})foreach(float x in new[]{-.4f,0,.4f})
            {
                for(int i=0;i<6;i++){SurfaceTip(0,x,z,.048f);yield return new WaitForFixedUpdate();}
                double before=Soil(0).Sum();
                for(int i=0;i<15;i++){SurfaceTip(0,x+Mathf.Sin(i*.5f)*.006f,z,.048f);yield return new WaitForFixedUpdate();}
                Assert.That(Soil(0).Sum(),Is.LessThan(before),$"遠抓後位置{x},{z}仍需清土。");
            }
        }

        [UnityTest]
        public IEnumerator OutsideTray_DoesNotClampStrokeOntoEdge()
        {
            for(int i=0;i<20;i++){SurfaceTip(0,-.47f,0,.048f);yield return new WaitForFixedUpdate();}
            Assert.That(zones[0].transform.InverseTransformPoint(tool.Tip.position).x,Is.LessThan(-.45f));
            var before=Soil(0);
            for(int i=0;i<40;i++)
            {
                SurfaceTip(0,-.455f,-.1f+i*.004f,.048f);yield return new WaitForFixedUpdate();
                TestContext.WriteLine($"盤外步{i}：目標X=-.455，實際={zones[0].transform.InverseTransformPoint(tool.Tip.position):F4}，收={zones[0].ReceivedContacts}，接受={zones[0].AcceptedContacts}，拒絕={zones[0].FootprintRejectedContacts}");
            }
            CollectionAssert.AreEqual(before,Soil(0));
        }

        [UnityTest]
        public IEnumerator GripHoverContactStationaryAndRelease_FollowActualToolAndPhysics()
        {
            for (int i = 0; i < 12; i++) { Tip(0, -.04f, 0, .075f); yield return null; }
            var original = Soil(0);
            for (int i = 0; i < 30; i++) { Tip(0, -.04f + i * .002f, 0, .075f); yield return null; }
            CollectionAssert.AreEqual(original, Soil(0), "刷毛在土面上方，不得因 Overlap 球範圍而清土。");
            for (int i = 0; i < 8; i++) { Tip(0, -.04f, 0, .020f); yield return null; }
            for (float elapsed = 0; elapsed < 2; elapsed += Time.deltaTime)
            {
                float x = -.04f + Mathf.PingPong(elapsed * .15f, .08f);
                Tip(0, x, 0, .020f); yield return null;
            }
            Assert.That(zones[0].Grid.RevealedRatio, Is.GreaterThan(0));
            Assert.That(zones[0].Grid.RevealedRatio, Is.LessThan(.7));
            Assert.That(flow.Rule.GetGrid(1).RevealedRatio, Is.Zero);
            Assert.That(flow.Rule.DamageCount, Is.Zero);
            // D 走真實鍵盤平移路徑，不改任何共用模擬器參數。
            var beforeMove = tool.Tip.position;
            Keys(Key.G, Key.D);
            float moveDeadline=Time.realtimeSinceStartup+1;
            while(Vector3.Distance(beforeMove, tool.Tip.position)<=.001f && Time.realtimeSinceStartup<moveDeadline) yield return new WaitForFixedUpdate();
            Keys(Key.G);
            Assert.That(Vector3.Distance(beforeMove, tool.Tip.position), Is.GreaterThan(.001));
            for (int i = 0; i < 8; i++) yield return null;
            var stationary = Soil(0);
            for (int i = 0; i < 12; i++) yield return null;
            CollectionAssert.AreEqual(stationary, Soil(0), "停著不動不能增加進度。");
            yield return PutDownBrush();
            for (int i = 0; i < 12; i++) yield return null;
            Assert.IsFalse(item.IsHeld);
            Assert.That(simulator.usePointAndClick,Is.EqualTo(pointModeBeforeGrab),"放開後還原進關前的滑鼠面板模式。");
            Assert.That(simulator.currentState.targetedDeviceInput,Is.EqualTo(targetBeforeGrab),"放開後還原原操控目標。");
            Assert.IsFalse(tool.GetComponent<DigXRBrushFeedback>().Held);
            var released = Soil(0);
            for (int i = 0; i < 20; i++) yield return null;
            CollectionAssert.AreEqual(released, Soil(0), "回原位過程不算刷動。");
        }

        [UnityTest, Category("DigMouseHud")]
        public IEnumerator SlowMouseBrushing_CleansWithoutDamage_WithoutSpeedButton()
        {
            Keys();
            for (int i = 0; i < 10; i++) { Tip(0, -.04f, 0, .048f); yield return null; }
            double before = Soil(0).Sum();
            double fastest = 0;
            int direction = 1;
            for (int i = 0; i < 200; i++)
            {
                float x = zones[0].transform.InverseTransformPoint(tool.Tip.position).x - zones[0].Layout.Position(0).x;
                direction = x > .035f ? -1 : x < -.035f ? 1 : direction;
                InputSystem.QueueStateEvent(testMouse, new MouseState { delta = new Vector2(direction * 6, 0) });
                yield return null;
                fastest = System.Math.Max(fastest, flow.Rule.GetAverageSpeed(0));
                Assert.IsFalse(flow.Rule.IsWarning(0));
            }
            Assert.That(fastest, Is.GreaterThan(.1));
            Assert.That(fastest, Is.LessThan(new DigBrushSettings().FastSpeed));
            Assert.That(Soil(0).Sum(), Is.LessThan(before));
            Assert.That(flow.Rule.DamageCount, Is.Zero);
            Assert.IsTrue(item.IsHeld);
        }

        [UnityTest, Category("DigMouseHud")]
        public IEnumerator SustainedFastTrackedMotion_WarnsThenDamagesThreeTimes_WithoutPrimingSoil()
        {
            bool warned = false, seen = false;
            double lastDamageAt = -999, seenAt = -999;
            int warningsBeforeDamage = 0;
            flow.Feedback += (zone, flags) =>
            {
                if ((flags & DigBrushFeedback.FirstSeen) != 0) { seen = true; seenAt = 60 - flow.Rule.RemainingTime; }
                if ((flags & DigBrushFeedback.Warning) != 0) { warned = true; warningsBeforeDamage++; }
                if ((flags & DigBrushFeedback.Damage) != 0)
                {
                    Assert.IsTrue(warned && seen);
                    double now = 60 - flow.Rule.RemainingTime;
                    Assert.That(now - seenAt, Is.GreaterThanOrEqualTo(.3), "首次發現保護期不能被繞過。");
                    Assert.That(now - lastDamageAt, Is.GreaterThanOrEqualTo(1), "真實輸入也必須遵守共用損傷冷卻。");
                    lastDamageAt = now; warned = false;
                }
            };
            for (int i = 0; i < 10; i++) { Tip(0, -.04f, 0, .020f); yield return null; }
            double fastest = 0;
            int direction = 1;
            Keys();
            for (float elapsed = 0; elapsed < 12 && !flow.Rule.HasEnded; elapsed += Time.deltaTime)
            {
                // 只用滑鼠位移，不按1、不開快刷模式；由實際Tip速度觸發原版損傷規則。
                float x = zones[0].transform.InverseTransformPoint(tool.Tip.position).x - zones[0].Layout.Position(0).x;
                int next = x > .035f ? -1 : x < -.035f ? 1 : direction;
                direction = next;
                InputSystem.QueueStateEvent(testMouse, new MouseState { delta = new Vector2(direction * 29, 0) });
                yield return null;
                fastest = System.Math.Max(fastest, flow.Rule.GetAverageSpeed(0));
            }
            Assert.That(fastest, Is.GreaterThan(new DigBrushSettings().FastSpeed));
            TestContext.WriteLine($"滑鼠最高平均速度={fastest:F3}，警告={warningsBeforeDamage}，損傷={flow.Rule.DamageCount}，狀態={flow.Rule.State}，露出={flow.Rule.GetGrid(0).RevealedRatio:F3}");
            Assert.That(warningsBeforeDamage, Is.GreaterThanOrEqualTo(3));
            Assert.That(flow.Rule.State, Is.EqualTo(DigChallengeState.DamagedOut));
            Assert.That(flow.Result.DamageCount, Is.EqualTo(3));
            Assert.That(flow.Result.Score.MistakePenalty, Is.EqualTo(150));
            Assert.IsFalse(item.Interactable.enabled);
        }

        [UnityTest]
        public IEnumerator ControlledTrackedBrushing_AllThreeArtifactsReachSuccessWithoutRuleShortcuts()
        {
            for (int zone = 0; zone < 3; zone++)
            {
                for (int i = 0; i < 10; i++) { Tip(zone, -.075f, -.05f, .020f); yield return null; }
                for (int row = 0; row < 5 && !flow.Rule.IsCompleted(zone); row++)
                for (float distance = 0; distance <= .15f && !flow.Rule.IsCompleted(zone); distance += .15f * Time.deltaTime)
                {
                    float x = row % 2 == 0 ? -.075f + distance : .075f - distance;
                    Tip(zone, x, -.05f + row * .025f, .020f); yield return null;
                    if(distance<.15f*Time.deltaTime*1.1f || distance>.14f)TestContext.WriteLine($"文物{zone}列{row}目標={zones[0].Layout.Position(zone)+new Vector2(x,-.05f+row*.025f)}，實際={zones[0].transform.InverseTransformPoint(tool.Tip.position):F4}，速度={flow.Rule.GetInstantSpeed(zone):F4}");
                }
                Assert.IsTrue(flow.Rule.IsCompleted(zone), $"第{zone + 1}件須靠實際刷頭路徑達標；露出={flow.Rule.GetGrid(zone).RevealedRatio}，狀態={flow.Rule.State}，剩餘={flow.Rule.RemainingTime}，刷頭={zones[0].transform.InverseTransformPoint(tool.Tip.position)}");
                Assert.That(flow.Rule.FoundCount, Is.EqualTo(zone + 1));
            }
            Assert.That(flow.Rule.State, Is.EqualTo(DigChallengeState.Succeeded));
            Assert.That(flow.Rule.DamageCount, Is.Zero);
            Assert.IsTrue(LevelSession.Result.Cleared);
            Assert.That(flow.Result.Score.ClearBonus, Is.EqualTo(1000));
            Assert.IsTrue(flow.Continue());
            Assert.IsFalse(LevelSession.IsActive);
        }

        [UnityTest]
        public IEnumerator EightSecondsAtOriginalSoilHeight_KeepContactsAndFinishLocalStrip()
        {
            for (int i = 0; i < 10; i++) { Tip(0, -.06f, 0, .048f); yield return new WaitForFixedUpdate(); }
            var zone = zones[0];
            int received = zone.ReceivedContacts, accepted = zone.AcceptedContacts, rejected = zone.HeightRejectedContacts;
            int movingSteps = 0, steps = 0, fastSteps = 0;
            for (float elapsed = 0; elapsed < 8; elapsed += Time.fixedDeltaTime)
            {
                Tip(0, -.06f + Mathf.PingPong(elapsed * .15f, .12f), 0, .048f);
                yield return new WaitForFixedUpdate();
                steps++;
                if (flow.Rule.IsBrushing(0)) movingSteps++;
                if (flow.Rule.IsFast(0)) fastSteps++;
            }
            string trace = $"共用回報={zone.ReceivedContacts - received}，接受={zone.AcceptedContacts - accepted}，高度排除={zone.HeightRejectedContacts - rejected}，清刷步={movingSteps}/{steps}，快刷步={fastSteps}，格高排除={zone.Grid.HeightRejectedCells}，最薄土={Soil(0).Min():F3}，露出={zone.Grid.RevealedRatio:F3}";
            TestContext.WriteLine(trace);
            Assert.That(zone.ReceivedContacts - received, Is.GreaterThan(steps * .9), trace);
            Assert.That(zone.HeightRejectedContacts - rejected, Is.Zero, trace);
            Assert.That(movingSteps, Is.GreaterThan(steps * .85), trace);
            Assert.That(fastSteps, Is.Zero, trace);
            Assert.That(Soil(0).Min(), Is.Zero.Within(1e-8), trace);
            Assert.That(zone.Grid.RevealedRatio, Is.GreaterThan(.2), trace);
            Assert.That(flow.Rule.DamageCount, Is.Zero, trace);
            Assert.That(flow.Rule.GetGrid(1).RevealedRatio, Is.Zero);
        }

        [UnityTest]
        public IEnumerator SixSecondsWithHeightJitter_KeepBrushingAndContinueIntoFreshSoil()
        {
            for (int i = 0; i < 10; i++) { Tip(0, -.06f, 0, .048f); yield return new WaitForFixedUpdate(); }
            var zone = zones[0];
            int rejected = zone.HeightRejectedContacts, steps = 0, moving = 0, fast = 0;
            double middle = -1;
            for (float elapsed = 0; elapsed < 6; elapsed += Time.fixedDeltaTime)
            {
                if (elapsed >= 3 && middle < 0) middle = zone.Grid.RevealedRatio;
                Tip(0, -.06f + Mathf.PingPong(elapsed * .15f, .12f), elapsed < 3 ? 0 : .018f,
                    .048f + .002f * Mathf.Sin(elapsed * 4));
                yield return new WaitForFixedUpdate();
                steps++; if (flow.Rule.IsBrushing(0)) moving++; if (flow.Rule.IsFast(0)) fast++;
            }
            string trace = $"步數={moving}/{steps}，快刷={fast}，高度排除={zone.HeightRejectedContacts - rejected}，前三秒露出={middle:F3}，六秒露出={zone.Grid.RevealedRatio:F3}";
            TestContext.WriteLine(trace);
            Assert.That(moving, Is.GreaterThan(steps * .85), trace);
            Assert.That(zone.HeightRejectedContacts - rejected, Is.Zero, trace);
            Assert.That(fast, Is.Zero, trace);
            Assert.That(middle, Is.GreaterThan(.2), trace);
            Assert.That(zone.Grid.RevealedRatio, Is.GreaterThan(middle), trace);
            Assert.That(flow.Rule.DamageCount, Is.Zero);
            Assert.That(flow.Rule.GetGrid(1).RevealedRatio, Is.Zero);
        }

        [UnityTest]
        public IEnumerator SimulatorMenuKey_PausesAndResumesWithoutKeepingBrushSelected()
        {
            Keys(Key.G, Key.Escape);
            for (int i = 0; i < 4; i++) yield return null;
            Assert.That(flow.Rule.State, Is.EqualTo(DigChallengeState.Paused));
            Assert.That(Time.timeScale, Is.Zero);
            Assert.IsFalse(item.IsHeld);
            double remaining = flow.Rule.RemainingTime;
            var soil = Soil(0);
            Keys();
            yield return new WaitForSecondsRealtime(.1f);
            CollectionAssert.AreEqual(soil, Soil(0));
            Assert.That(flow.Rule.RemainingTime, Is.EqualTo(remaining));
            Keys(Key.Escape);
            for (int i = 0; i < 4; i++) yield return null;
            Keys();
            Assert.That(flow.Rule.State, Is.EqualTo(DigChallengeState.Playing));
            Assert.That(Time.timeScale, Is.EqualTo(1));
            Assert.IsFalse(item.IsHeld, "恢復後須重新拿起，不能讓暫停前的筆劃自動繼續。");
        }
    }
#endif
}
