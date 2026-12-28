using System;
using UnityEngine;

namespace Overload.Presentation
{
    public static class FontResolver
    {
        // Include the dynamic labels as well as the strings visible at load.
        public const string Glyphs = "过载协议外环数据港训练场第波生命值伏特原型机磁轨电弧枪自动射击" +
            "移冲刺就绪穿敌擦弹超频重置脉释放暂停继续按右键或靶标摧毁充能命中清除" +
            "秒无伤害已恢复静音开启关闭退出返回实战演练中空格鼠方向满再试" +
            "战斗装备配置武器槽点击位后选择与阶数空移除套装四件激活两常规场可三指定兵种替换当前刷怪组合原始快捷切换首开始损毁废料残" +
            "熔融能源井暗琥珀核心主脑塔特斯拉离子透狙击炮破片霰弹微型追踪巢引力迫高频光刃浮游割棱镜折射束战术台" +
            "虫分裂母体护盾锋者发生自爆球散相幽灵人的次幕杀" +
            "×。一上下不个买于亡付仪价会低作侵保像先免入全其内军冷减到制功加匹升半单却压去受各同吸周和品售商围在块基填墙增多大失奇完容导少局层屏左市带并库应店度延弃影径得急感成所执扩把拷持挥振接撞操支收攻斩断新时普暴最有期未本条极枚案概模步死殉每永法洞派流漏火炉炸焦献率用甲留目直短础祭程站端米精素级纳终结给聚至芯英范获虹行补解记请谐贝购费走越足跃距跳远通速造遇道量铸链锁锤长闪间降限随震项领颗验黑齐！，" +
            "余利剩励十双壁奖字官察役扫狂猎监线胜连钻" +
            "专为久也仅从任份使共写决净准初千取名图圈垒存客家对建式录待意戏技提效权查树档检热现盘确碎示神科突立等算累约美菜袭触计认话败资达还进金鉴钟钢铁页预额鸣" +
            "乐声节设调部钮" +
            "–且临传但信偏具刻包化占反变叠固地埋婪密将尚布帧幅弱强息情扣披抵拾挡掉推救易显板析校氮池液炼玻理璃疫看瞬矢碰稀管绿翠臂良色落血该详贪跌身转近采针附陷集零雷青风飞（）；" +
            "ABCDEFGHIJKLMNOPQRSTUVWXYZ<> 0123456789.:-+/[]%·";

        public static bool Covers(Font font, string text)
        {
            if (!font) return false;
            font.RequestCharactersInTexture(text, 20, FontStyle.Normal);
            foreach (char c in text)
                if (!char.IsWhiteSpace(c) && !font.HasCharacter(c)) return false;
            return true;
        }

        public static Font Resolve()
        {
            var font = Resources.Load<Font>("Fonts/NotoSansSC-Regular");
            if (!Covers(font, Glyphs)) font = Font.CreateDynamicFontFromOSFont("Microsoft YaHei", 20);
            if (!Covers(font, Glyphs)) throw new InvalidOperationException("Missing required Chinese HUD glyphs");
            Debug.Log($"[M7] Font OK: {font.name}, {Glyphs.Length} glyph checks");
            return font;
        }
    }
}
