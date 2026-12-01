using UnityEngine;
using S.Core;

namespace S.Battle
{
    public sealed class BattleMenus : MonoBehaviour
    {
        BattleSession game;
        int selected = -1;
        GUIStyle label, title, cell, panel;
        GUIStyle localLabel, localTitle, localCell, slotLabel, localSlotLabel;
        readonly GUIContent measure = new GUIContent();
        [SerializeField] Font textFont;
        [SerializeField] Font headingFont;
        [SerializeField] Font localizedFont;
        public void Bind(BattleSession session) => game = session;
        void OnDisable() => selected = -1;

        void Prepare()
        {
            label = new GUIStyle(GUI.skin.label) { font=textFont, fontSize=17, alignment=TextAnchor.MiddleLeft };
            title = new GUIStyle(label) { font=headingFont, fontSize=23, alignment=TextAnchor.MiddleCenter };
            cell = new GUIStyle(GUI.skin.button) { font=textFont, fontSize=16 };
            localLabel = new GUIStyle(label) { font = localizedFont };
            localTitle = new GUIStyle(title) { font = localizedFont };
            localCell = new GUIStyle(cell) { font = localizedFont };
            slotLabel = new GUIStyle(label) { fontSize = cell.fontSize, alignment = TextAnchor.MiddleCenter };
            localSlotLabel = new GUIStyle(slotLabel) { font = localizedFont };
            panel = new GUIStyle(GUI.skin.box);
        }
        bool Button(float x,float y,float w,float h,string text) => GUI.Button(new Rect(x,y,w,h),text,localCell);

        // Use the actual face for each part of a mixed caption. IMGUI can resolve
        // fallback text differently from Font.RequestCharactersInTexture.
        void MixedLabel(Rect rect, GUIStyle latin, GUIStyle local, string prefix, string caption, string suffix)
        {
            if (Event.current.type != EventType.Repaint) return;
            const float gap = 4f;
            float a = Width(prefix, latin), b = Width(caption, local), c = Width(suffix, latin);
            float total = a + b + c + (a > 0 ? gap : 0) + (c > 0 ? gap : 0);
            float x = latin.alignment == TextAnchor.MiddleCenter ? Mathf.Max(0, (rect.width-total)*.5f) : 0;
            GUI.BeginClip(rect);
            DrawPart(prefix, latin, a);
            DrawPart(caption, local, b);
            DrawPart(suffix, latin, c);
            GUI.EndClip();

            void DrawPart(string value, GUIStyle style, float width)
            {
                if (width <= 0) return;
                measure.text = value;
                style.Draw(new Rect(x, 0, width, rect.height), measure, false, false, false, false);
                x += width + gap;
            }
        }

        float Width(string value, GUIStyle style)
        {
            if (string.IsNullOrEmpty(value)) return 0;
            measure.text = value;
            return Mathf.Ceil(style.CalcSize(measure).x);
        }
        void OnGUI()
        {
            if (!game) return;
#if UNITY_EDITOR || BATTLE_FRAME_TRACE
            using var trace = new BattleFrameTrace.Span(FrameTask.HudGUI);
#endif
            if (label == null) Prepare();
            float scale=Mathf.Min(Screen.width/960f,Screen.height/540f);
            var previous=GUI.matrix;
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-960*scale)/2,(Screen.height-540*scale)/2,0),Quaternion.identity,Vector3.one*scale);
            DrawMenu();
            GUI.matrix=previous;
        }
        void DrawMenu()
        {
            if (game.Playing)
            {
                if (game.InteractionPrompt != null)
                    GUI.Label(new Rect(280, 320, 400, 40), game.InteractionPrompt, localTitle);
                return;
            }
            if (game.Screen == ScreenState.Bag)
            {
                GUI.Box(new Rect(115,74,730,389),"",panel);
                GUI.Label(new Rect(142,90,250,27),"装备",localLabel);
                for(int i=0;i<8;i++) Slot(i,142+(i%4)*171,125+(i/4)*38);
                GUI.Label(new Rect(142,204,250,27),"背包",localLabel);
                for(int i=0;i<15;i++) Slot(i+8,142+(i%5)*136,238+(i/5)*39,130);
                if(selected>=8 && Button(142,396,120,36,"丢弃"))
                {
                    game.Run.Bag[selected-8]=null; selected=-1;
                }
                if(Button(687,396,122,36,"返回")) {selected=-1;game.Resume();}
                return;
            }
            GUI.Box(new Rect(210,175,540,190),"",panel);
            if(game.Screen==ScreenState.Upgrade)
            {
                bool chest = game.Reward == RewardSource.EliteChest;
                string heading = chest ? (game.FirstChestPick < 0 ? "精英宝箱 · 选择两件" : "精英宝箱 · 再选一件")
                    : game.Reward == RewardSource.UpgradeStation ? "升级台 · 选择一件" : "升级";
                MixedLabel(new Rect(225,188,510,34), title, localTitle, null, heading,
                    game.Reward == RewardSource.Level ? $"Lv.{game.Run.Level}" : null);
                bool room = System.Array.IndexOf(game.Run.Bag, null) >= 0;
                float spacing = 495f / game.Offers.Length;
                for (int i = 0; i < game.Offers.Length; i++)
                {
                    GUI.enabled = room && i != game.FirstChestPick;
                    if (Button(235 + i * spacing,243,spacing - 8,50,Parts.Name(game.Offers[i])))
                    {
                        game.Choose(i);
                        break;
                    }
                }
                GUI.enabled = true;
                if (Button(chest ? 395 : 337,312,chest ? 170 : 130,32,room ? "背包" : "整理背包")) game.OpenBag();
                if (!chest && Button(493,312,130,32,"跳过")) game.Choose(-1);
                return;
            }
            bool paused=game.Screen==ScreenState.Pause;
            GUI.Label(new Rect(230,201,500,40),paused?"暂停":game.Screen==ScreenState.Victory?"胜利":"失败",localTitle);
            if(paused && Button(335,277,134,41,"继续"))game.Resume();
            if(Button(paused?490:410,277,140,41,"重新开始"))game.Restart();
        }
        void Slot(int i,float x,float y,float width=164)
        {
            var item=game.Run.At(i);
            var old=GUI.backgroundColor;
            if(i==selected) GUI.backgroundColor=new Color(.58f,.85f,1f);
            var rect = new Rect(x,y,width,33);
            bool pressed = GUI.Button(rect, item == null ? "—" : string.Empty, localCell);
            if (item != null)
                MixedLabel(rect, slotLabel, localSlotLabel, null, Parts.Name(item.Kind), $"Lv.{item.Level}");
            if(pressed)
            {
                if(selected<0) {if(item!=null)selected=i;}
                else if(selected==i)selected=-1;
                else if(game.Run.Move(selected,i)) {game.Gun.Refresh();selected=-1;}
            }
            GUI.backgroundColor=old;
        }
    }
}
