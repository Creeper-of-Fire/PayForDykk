using Godot;
using MegaCrit.Sts2.Core.Logging;
using QRCoder;

#pragma warning disable CS1591 // 缺少对公共可见类型或成员的 XML 注释

namespace PayForDykk.Main;

public static class PayWallManager
{
    private static Window? PayWindow { get; set; }

    private static bool _isVerified = false;

    public static async Task ShowPayWall()
    {
        if (PayWindow != null && GodotObject.IsInstanceValid(PayWindow))
            return;

        _isVerified = false;
        // 挂起游戏
        var tree = (SceneTree)Engine.GetMainLoop();
        tree.Paused = true;

        PayWindow = new Window
        {
            Title = "Dykk 安全支付中心",
            Size = new Vector2I(500, 850),
            Exclusive = true,
            Transient = true,
            Unresizable = true,
            AlwaysOnTop = true,
            ProcessMode = Node.ProcessModeEnum.Always
        };

        var bg = new ColorRect { Color = Colors.White, CustomMinimumSize = new Vector2(500, 850) };
        PayWindow.AddChild(bg);

        var margin = new MarginContainer { CustomMinimumSize = new Vector2(500, 850) };
        margin.AddThemeConstantOverride("margin_top", 20);
        margin.AddThemeConstantOverride("margin_left", 30);
        margin.AddThemeConstantOverride("margin_right", 30);
        margin.AddThemeConstantOverride("margin_bottom", 20);

        var vbox = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Begin };
        margin.AddChild(vbox);

        // 顶部标题
        var header = new RichTextLabel
        {
            BbcodeEnabled = true,
            Text = "[center][color=#333333][font_size=18]订单详情[/font_size][/color][/center]",
            FitContent = true
        };
        vbox.AddChild(header);

        // 金额部分
        var price = new RichTextLabel
        {
            BbcodeEnabled = true,
            Text = "[center][b][color=black][font_size=48]¥ 20.00[/font_size][/color][/b][/center]",
            FitContent = true
        };
        vbox.AddChild(price);

        // 华丽的分割线
        vbox.AddChild(new ColorRect { Color = Color.FromHtml("EEEEEE"), CustomMinimumSize = new Vector2(0, 2) });
        vbox.AddChild(new Control { CustomMinimumSize = new Vector2(0, 15) });

        var label = new RichTextLabel
        {
            BbcodeEnabled = true,
            Text =
                """
                [color=#666666][font_size=14]
                [b]关于本次收费的严正声明：[/b]
                [font_size=14]
                你正在尝试“白嫖”一份处于[i]被迫害状态[/i]的珍贵遗产。

                [b]为什么你要付钱？[/b]
                答案很简单：[color=red]因为外面有倒狗。[/color] 
                倒狗在举报我，在偷我的代码……好吧，其实有没有倒狗并不重要，但[u]“有倒狗”是我收钱的理由嘛[/u]。

                我本可以打好标签、锁好国区、正常发布本NSFW模组。但我选择了最容易被下架的方式——如果不被下架，我怎么向你证明我正在被针对？不被针对，我怎么结晶我的孝子贤孙？又怎么能理直气壮地锁群收费？
                而且，锁了国区你们就看不到我了呀！我怎么当网红？

                [b]扫码支付 20.0 元，你将获得：[/b]
                1. 游戏的正常运行权（直至你下次抽到这张卡）
                2. 每天在群里和我一起骂倒狗的集体荣誉感
                3. 成为有主人的狗的安心感……人类就是寻求安心的动物呀

                [center][wave amp=50 freq=2][color=red][b]不付钱？那就让你的存档一起殉葬吧。[/b][/color][/wave][/center]
                [/font_size]
                """,
            CustomMinimumSize = new Vector2(440, 160),
        };
        vbox.AddChild(label);

        // --- 动态生成二维码的核心部分 ---
        // 这里的文本可以是网址(https://...)，也可以是一段嘲讽话
        string qrText = "https://www.bilibili.com/video/BV1GJ411x7h7/"; // 比如放个Rickroll网址

        Texture2D qrTexture = GenerateGodotQRCode(qrText);

        var qrImage = new TextureRect
        {
            Texture = qrTexture,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            CustomMinimumSize = new Vector2(200, 200)
        };
        vbox.AddChild(qrImage);

        var qrHint = new Label
        {
            Text = "请使用支付宝/微信扫码支付",
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        qrHint.AddThemeColorOverride("font_color", Color.FromHtml("999999"));
        vbox.AddChild(qrHint);

        // --- “我已付款” 按钮 ---
        var payButton = new Button
        {
            Text = "我已完成支付",
            CustomMinimumSize = new Vector2(0, 50),
        };
        // 模仿支付宝蓝
        var style = new StyleBoxFlat
        {
            BgColor = Color.FromHtml("108EE9"), CornerRadiusTopLeft = 5, CornerRadiusTopRight = 5, CornerRadiusBottomLeft = 5,
            CornerRadiusBottomRight = 5
        };
        payButton.AddThemeStyleboxOverride("normal", style);
        payButton.AddThemeColorOverride("font_color", Colors.White);

        payButton.Pressed += () => { _ = StartVerificationProcess(PayWindow); };
        vbox.AddChild(payButton);

        PayWindow.AddChild(margin);
        tree.Root.AddChild(PayWindow);
        PayWindow.PopupCentered();

        // 拦截关闭请求
        PayWindow.CloseRequested += () =>
        {
            if (!_isVerified) Log.Info("支付未完成，无法关闭窗口。");
        };

        // 异步等待，直到验证通过
        while (GodotObject.IsInstanceValid(PayWindow) && !_isVerified)
        {
            await Task.Delay(200);
        }

        // 验证通过后，解除暂停并清理
        tree.Paused = false;
        PayWindow.QueueFree();
    }

    /// <summary>
    /// 模拟“正常”的验证流程
    /// </summary>
    private static async Task StartVerificationProcess(Window parent)
    {
        // 弹出验证小窗口
        var verifyWin = new Window
        {
            Title = "安全验证中...",
            Size = new Vector2I(350, 180),
            Exclusive = true,
            Transient = true,
            AlwaysOnTop = true,
            Unresizable = true,
            Borderless = true,
            ProcessMode = Node.ProcessModeEnum.Always
        };

        var panel = new Panel { CustomMinimumSize = new Vector2(350, 180) };
        var style = new StyleBoxFlat
        {
            BgColor = Colors.White,
            BorderWidthBottom = 1, BorderWidthLeft = 1, BorderWidthRight = 1, BorderWidthTop = 1,
            BorderColor = Color.FromHtml("CCCCCC"),
            ShadowSize = 10, ShadowColor = new Color(0, 0, 0, 0.1f)
        };
        panel.AddThemeStyleboxOverride("panel", style);
        verifyWin.AddChild(panel);

        var vbox = new VBoxContainer
        {
            Alignment = BoxContainer.AlignmentMode.Center,
            AnchorsPreset = (int)Control.LayoutPreset.FullRect
        };
        panel.AddChild(vbox);

        var label = new Label
        {
            Text = "正在联系云端支付服务器...",
            HorizontalAlignment = HorizontalAlignment.Center
        };
        label.AddThemeColorOverride("font_color", Color.FromHtml("333333"));
        vbox.AddChild(label);

        var progress = new ProgressBar
        {
            CustomMinimumSize = new Vector2(250, 10),
            ShowPercentage = false,
            Value = 0
        };
        vbox.AddChild(progress);

        var tree = (SceneTree)Engine.GetMainLoop();
        tree.Root.AddChild(verifyWin);
        verifyWin.PopupCentered();

        // --- 模拟正常的验证进度 ---
        string[] steps =
        {
            "正在查询流水号...",
            "正在拦截倒狗恶意干扰...",
            "正在确认孝子身份...",
            "支付确认成功！"
        };

        for (int i = 0; i < steps.Length; i++)
        {
            label.Text = steps[i];
            for (int p = 0; p < 25; p++)
            {
                progress.Value += 1;
                await Task.Delay(20); // 总共约 2-3 秒
            }
        }

        label.AddThemeColorOverride("font_color", Color.FromHtml("228B22")); // 绿色
        label.Text = "✅ 验证通过！祝您游戏愉快。";

        await Task.Delay(1500); // 让玩家看一眼成功信息

        _isVerified = true; // 触发主循环退出
        verifyWin.QueueFree();
    }

    /// <summary>
    /// 使用 QRCoder 生成二维码并转换为 Godot 纹理
    /// </summary>
    private static Texture2D GenerateGodotQRCode(string text)
    {
        // 1. 生成二维码的原始矩阵数据
        using QRCodeGenerator qrGenerator = new QRCodeGenerator();
        // ECCLevel.Q 允许约 25% 的容错率
        using QRCodeData qrCodeData = qrGenerator.CreateQrCode(text, QRCodeGenerator.ECCLevel.Q);

        // 获取二维码矩阵的大小 (通常是 20~40 之间)
        int matrixSize = qrCodeData.ModuleMatrix.Count;

        // 放大倍数。如果直接按矩阵大小生成，图片只有 30x30 像素，放大会模糊。
        // 我们在代码里把它放大10倍，变成 300x300 的高清图片。
        int scale = 10;
        int imgSize = matrixSize * scale;

        // 2. 创建一个空白的 Godot Image (Godot 4.x API)
        Image img = Image.CreateEmpty(imgSize, imgSize, false, Image.Format.Rgba8);

        // 填充白色背景
        img.Fill(Colors.White);

        // 3. 遍历矩阵，画黑块
        for (int y = 0; y < matrixSize; y++)
        {
            for (int x = 0; x < matrixSize; x++)
            {
                // ModuleMatrix 里的 true 代表黑色，false 代表白色
                if (qrCodeData.ModuleMatrix[y][x])
                {
                    // 把 1 个矩阵点放大成 scale * scale 的像素块
                    for (int dy = 0; dy < scale; dy++)
                    {
                        for (int dx = 0; dx < scale; dx++)
                        {
                            img.SetPixel(x * scale + dx, y * scale + dy, Colors.Black);
                        }
                    }
                }
            }
        }

        // 4. 将 Image 转换为能在界面上显示的 Texture2D
        return ImageTexture.CreateFromImage(img);
    }
}