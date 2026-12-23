using System;
internal static class SetInfo {
    public static readonly string[] Id={"Knight","Hornet","Lace","Sherma"};
    public static readonly string[] Name={"小骑士","大黄蜂","蕾丝","谢尔玛"};
    public static readonly string[] Role="Arrow Help AppStarting Wait Crosshair IBeam NWPen No SizeAll SizeWE SizeNESW Hand SizeNS SizeNWSE UpArrow Pin".Split();
    public static readonly string[] Label="常规选择 帮助选择 后台运行 忙碌等待 精确选择 文本输入 手写笔 不可用 移动 水平缩放 斜向缩放↗ 链接选择 垂直缩放 斜向缩放↘ 备用选择 位置选择".Split();
    public static readonly string[][] Pose={
        "手持骨钉 歪头思索 坐地等待 闭眼静坐 横钉瞄准 竖钉立正 鹅毛笔绘 无语眯眼 披风浮空 斗篷展开 斜向冲刺 伸手指向 纵身起跳 低空突进 拄钉待命 团成球睡".Split(),
        "优雅站立 淡定疑惑 坐地加载 安静等待 斗篷出针 认真盯屏 凶萌握笔 凶萌拒绝 灵动冲刺 害羞腮红 提针起飞 开心笑眼 摊成蜂饼 低空突进 准备出击 闭眼小憩".Split(),
        "挥手挑衅 托腮好奇 坐地摆针 不耐烦等 持针瞄准 双手横针 金针点地 抱臂冷眼 轻盈旋身 竖针待命 腾空跃起 自信持剑 气鼓鼓趴平 斜向突刺 架剑迎战 闭眼傲娇".Split(),
        "提铃出发 歪头疑问 小步赶路 静坐祈祷 准备敲铃 乖巧站好 写朝圣卷 缩手犯难 蹦跳前行 张臂摇铃 轻快小跑 红脸唱歌 高举欢呼 迈步朝圣 精神立正 裹毯小睡".Split()
    };
    public static readonly int[] Sizes={32,48,64,96,128,256};
    public static string FileName(int k,int i){return Id[k]+"/"+Role[i]+(i==2?".ani":".cur");}
}
