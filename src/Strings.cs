namespace QingpingWidget;

/// Every text the user sees, in all languages side by side: a missing translation does not compile.
public sealed class Strings(string? language)
{
    public static readonly (string Name, string Id)[] Languages =
        [("English", "en"), ("中文", "zh"), ("Tiếng Việt", "vi"), ("Українська", "uk"), ("руцкий", "ru")];

    public static Strings Current { get; private set; } = new("en");
    public static void Use(string? language) => Current = new(language);

    readonly int _index = Math.Max(0, Array.FindIndex(Languages, l => l.Id == language));
    string Pick(string en, string zh, string vi, string uk, string ru) => _index switch { 1 => zh, 2 => vi, 3 => uk, 4 => ru, _ => en };

    // ---------- widget ----------
    public string Temperature => Pick("Temperature", "温度", "Nhiệt độ", "Температура", "Температура");
    public string Humidity => Pick("Humidity", "湿度", "Độ ẩm", "Вологість", "Влажность");
    public string Battery => Pick("Battery", "电量", "Pin", "Заряд", "Заряд");
    public string ShowOnChart => Pick("Show on the chart", "在图表中显示", "Hiện trên biểu đồ", "Показати на графіку", "Показать на графике");
    public string Collapse => Pick("Collapse (Esc)", "收起 (Esc)", "Thu gọn (Esc)", "Згорнути (Esc)", "Свернуть (Esc)");
    public string ChangeRange => Pick("Change period: 24 hours, 7 days, 1 hour, 6 hours", "切换时段：24 小时、7 天、1 小时、6 小时", "Đổi khoảng: 24 giờ, 7 ngày, 1 giờ, 6 giờ",
        "Змінити період: 24 години, 7 днів, 1 година, 6 годин", "Сменить период: 24 часа, 7 дней, 1 час, 6 часов");
    public string NoChartYet => Pick("Collecting data for the chart", "正在收集图表数据", "Đang thu thập dữ liệu", "Збираю дані для графіка", "Коплю данные для графика");
    public string Range(int hours) => hours == 168 ? Pick("7 d", "7 天", "7 ngày", "7 дн", "7 дн") : $"{hours} {Pick("h", "小时", "giờ", "год", "ч")}";
    public string Since(string time) => string.Format(Pick("from {0}", "自 {0}", "từ {0}", "з {0}", "с {0}"), time);

    // ---------- air and sensor status ----------
    public string Fresh => Pick("The air is fresh", "空气清新", "Không khí trong lành", "Повітря свіже", "Воздух свежий");
    public string FreshHumid => Pick("Fresh but humid", "空气清新，但潮湿", "Trong lành nhưng ẩm", "Свіжо, але волого", "Свежо, но влажно");
    public string FreshHot => Pick("Fresh but hot", "空气清新，但偏热", "Trong lành nhưng nóng", "Свіжо, але спекотно", "Свежо, но жарко");
    public string Ventilate => Pick("Time to air the room", "建议通风", "Nên thông gió", "Варто провітрити", "Стоит проветрить");
    public string Stuffy => Pick("Stuffy, open a window", "空气闷，请开窗", "Ngột ngạt, hãy mở cửa sổ", "Душно, відчиніть вікно", "Душно, откройте окно");
    public string WaitingCo2 => Pick("Waiting for CO₂…", "等待 CO₂ 读数…", "Đang chờ số đo CO₂…", "Чекаю на показники CO₂…", "Жду показания CO₂…");
    public string Offline => Pick("The sensor is offline", "传感器离线", "Cảm biến ngoại tuyến", "Датчик не в мережі", "Датчик не в сети");
    public string BluetoothOff => Pick("Bluetooth is off", "蓝牙已关闭", "Bluetooth đang tắt", "Bluetooth вимкнено", "Bluetooth выключен");
    public string OldData => Pick("The sensor is asleep, old data", "传感器休眠，数据较旧", "Cảm biến đang ngủ, dữ liệu cũ", "Датчик спить, дані старі", "Датчик спит, данные старые");
    public string Searching => Pick("Looking for the sensor…", "正在查找传感器…", "Đang tìm cảm biến…", "Шукаю датчик…", "Ищу датчик…");
    public string TrayWaiting => Pick("Qingping: waiting for data", "Qingping：等待数据", "Qingping: đang chờ dữ liệu", "Qingping: чекаю на дані", "Qingping: жду данные");
    public string Trend(int change) => $"{(change > 0 ? "↑" : "↓")} {Math.Abs(change)} {Pick("in 15 min", "/ 15 分钟", "trong 15 phút", "за 15 хв", "за 15 мин")}";
    public string Updated(string age) => string.Format(Pick("Updated {0}", "更新于 {0}", "Cập nhật {0}", "Оновлено {0}", "Обновлено {0}"), age);

    // ---------- time and daily summary ----------
    string Minutes => Pick("min", "分钟", "phút", "хв", "мин");
    string Hours => Pick("h", "小时", "giờ", "год", "ч");
    public string Age(TimeSpan a) => a.TotalMinutes < 1 ? Pick("just now", "刚刚", "vừa xong", "щойно", "только что")
        : string.Format(Pick("{0} ago", "{0}前", "{0} trước", "{0} тому", "{0} назад"), a.TotalHours < 1 ? $"{(int)a.TotalMinutes} {Minutes}" : $"{(int)a.TotalHours} {Hours}");
    string Duration(TimeSpan t) => t.TotalMinutes < 1 ? Pick("never", "无", "không lần nào", "жодного разу", "ни разу")
        : t.TotalHours < 1 ? $"{(int)t.TotalMinutes} {Minutes}" : $"{(int)t.TotalHours} {Hours} {t.Minutes} {Minutes}";
    public string Today => Pick("Today", "今天", "Hôm nay", "Сьогодні", "Сегодня");
    public string Yesterday => Pick("Yesterday", "昨天", "Hôm qua", "Учора", "Вчера");
    public string Summary(string day, DayStats? d, int limit) => $"{day}: " + (d is null ? Pick("no data", "无数据", "chưa có dữ liệu", "немає даних", "нет данных")
        : string.Format(Pick("average {0:0}, max {1:0}\nAbove {2} ppm: {3}", "平均 {0:0}，最高 {1:0}\n高于 {2} ppm：{3}", "TB {0:0}, cao nhất {1:0}\nTrên {2} ppm: {3}",
            "у середньому {0:0}, макс. {1:0}\nВище {2} ppm: {3}", "в среднем {0:0}, макс. {1:0}\nВыше {2} ppm: {3}"), d.Average, d.Max, limit, Duration(d.Above)));

    // ---------- alerts ----------
    public string AlertStuffy => Pick("It is stuffy. Time to air the room.", "空气闷，请开窗通风。", "Ngột ngạt. Hãy thông gió căn phòng.", "Душно. Час провітрити кімнату.", "Душно. Пора проветрить комнату.");
    public string AlertHumid => Pick("Turn on a dehumidifier or air conditioner: long dampness leads to mould.", "请开启除湿机或空调：长期潮湿会滋生霉菌。", "Hãy bật máy hút ẩm hoặc điều hòa: ẩm lâu ngày sẽ sinh nấm mốc.",
        "Увімкніть осушення або кондиціонер: від тривалої вологості з'являється пліснява.", "Включите осушение или кондиционер: при долгой сырости появляется плесень.");
    public string AlertHot => Pick("It is hot in the room.", "房间偏热。", "Trong phòng đang nóng.", "У кімнаті спекотно.", "В комнате жарко.");

    // ---------- menu ----------
    public string View => Pick("View", "视图", "Kiểu hiển thị", "Вигляд", "Вид");
    public string ViewFull => Pick("Full with chart", "完整（含图表）", "Đầy đủ có biểu đồ", "Повний із графіком", "Полный с графиком");
    public string ViewMid => Pick("Without chart", "不含图表", "Không có biểu đồ", "Без графіка", "Без графика");
    public string ViewRing => Pick("Ring", "圆环", "Vòng tròn", "Кільце", "Кольцо");
    public string ViewRow => Pick("Row", "单行", "Một dòng", "Рядок", "Строка");
    public string Size => Pick("Size", "大小", "Kích thước", "Розмір", "Размер");
    public string SizeNormal => Pick("Normal", "标准", "Thường", "Звичайний", "Обычный");
    public string SizeLarge => Pick("Large", "大", "Lớn", "Великий", "Крупный");
    public string SizeHuge => Pick("Extra large", "特大", "Rất lớn", "Дуже великий", "Очень крупный");
    public string Theme => Pick("Theme", "主题", "Giao diện", "Тема", "Тема");
    public string ThemeName(string id) => id switch
    {
        "dark" => Pick("Dark", "深色", "Tối", "Темна", "Тёмная"),
        "black" => Pick("Black", "黑色", "Đen", "Чорна", "Чёрная"),
        "midnight" => Pick("Midnight", "午夜", "Nửa đêm", "Північ", "Полночь"),
        "forest" => Pick("Forest", "森林", "Rừng", "Ліс", "Лес"),
        "light" => Pick("Light", "浅色", "Sáng", "Світла", "Светлая"),
        "sand" => Pick("Sand", "沙色", "Cát", "Пісок", "Песок"),
        _ => Pick("Same as Windows", "跟随 Windows", "Theo Windows", "Як у Windows", "Как в Windows"),
    };
    public string Transparency => Pick("Transparency", "透明度", "Độ trong suốt", "Прозорість", "Прозрачность");
    public string Background(int percent) => $"{Pick("Background", "背景", "Nền", "Тло", "Фон")}: {percent} %";
    public string WholeWidget(int percent) => $"{Pick("Whole widget", "整个小组件", "Toàn bộ tiện ích", "Увесь віджет", "Весь виджет")}: {percent} %";
    public string Alerts => Pick("Alerts", "提醒", "Cảnh báo", "Попередження", "Предупреждения");
    public string Heat => Pick("Heat", "高温", "Nóng", "Спека", "Жара");
    public string AlertFrom(string what, int value, string unit) => $"{what}: {Pick("from", "≥", "từ", "від", "от")} {value} {unit}";
    public string AlertOff(string what) => $"{what}: {Pick("off", "不提醒", "tắt", "не попереджати", "не предупреждать")}";
    public string HighCo2 => Pick("High CO₂", "CO₂ 过高", "CO₂ cao", "Високий CO₂", "Высокий CO₂");
    public string Co2Colours => Pick("Yellow and red CO₂ colour", "CO₂ 黄色和红色阈值", "Màu vàng và đỏ của CO₂", "Жовтий і червоний колір CO₂", "Жёлтый и красный цвет CO₂");
    public string LimitsNormal => Pick("From 1000 and 1400 ppm", "1000 和 1400 ppm 起", "Từ 1000 và 1400 ppm", "Від 1000 і 1400 ppm", "От 1000 и 1400 ppm");
    public string LimitsStrict => Pick("Stricter: from 800 and 1000 ppm", "更严格：800 和 1000 ppm 起", "Chặt hơn: từ 800 và 1000 ppm", "Суворіше: від 800 і 1000 ppm", "Строже: от 800 и 1000 ppm");
    public string Sensor => Pick("Sensor", "传感器", "Cảm biến", "Датчик", "Датчик");
    public string SendData => Pick("Send data", "上传数据", "Gửi dữ liệu", "Надсилати дані", "Присылать данные");
    public string EveryMinutes(int n) => string.Format(Pick("Every {0} minutes", "每 {0} 分钟", "Mỗi {0} phút", "Кожні {0} хвилин", "Каждые {0} минут"), n);
    public string EveryHour => Pick("Every hour, saves battery", "每小时，省电", "Mỗi giờ, tiết kiệm pin", "Раз на годину, береже батарею", "Раз в час, бережёт батарею");
    public string Keys => Pick("Qingping keys…", "Qingping 密钥…", "Khóa Qingping…", "Ключі Qingping…", "Ключи Qingping…");
    public string Csv => Pick("History as CSV", "CSV 历史记录", "Lịch sử CSV", "Історія в CSV", "История в CSV");
    public string Behaviour => Pick("Behaviour", "行为", "Hoạt động", "Поведінка", "Поведение");
    public string OnTop => Pick("Always on top", "始终置顶", "Luôn ở trên cùng", "Поверх усіх вікон", "Поверх всех окон");
    public string HideFullscreen => Pick("Hide in full-screen games and video", "全屏游戏和视频时隐藏", "Ẩn khi chơi game và xem video toàn màn hình", "Ховати в повноекранних іграх і відео", "Прятать в полноэкранных играх и видео");
    public string IgnoreMouse => Pick("Ignore the mouse", "忽略鼠标", "Bỏ qua chuột", "Не реагувати на мишу", "Не реагировать на мышь");
    public string Autostart => Pick("Start with Windows", "开机启动", "Khởi động cùng Windows", "Запускати разом із Windows", "Запускать вместе с Windows");
    public string ShowHide => Pick("Show / hide", "显示 / 隐藏", "Hiện / ẩn", "Показати / сховати", "Показать / скрыть");
    public string Exit => Pick("Exit", "退出", "Thoát", "Вихід", "Выход");

    // ---------- Qingping cloud ----------
    public string NoCloud => Pick("No connection to the Qingping cloud", "无法连接 Qingping 云", "Không kết nối được đám mây Qingping", "Немає зв'язку з хмарою Qingping", "Нет связи с облаком Qingping");
    public string BadKeys => Pick("Qingping rejected the App Key or App Secret", "Qingping 未接受 App Key 或 App Secret", "Qingping không chấp nhận App Key hoặc App Secret", "Qingping не прийняв App Key або App Secret", "Qingping не принял App Key или App Secret");
    public string NoSensor => Pick("This Qingping account has no CO₂ sensor", "此 Qingping 账户中没有 CO₂ 传感器", "Tài khoản Qingping này không có cảm biến CO₂", "У цьому акаунті Qingping немає датчика CO₂", "В этом аккаунте Qingping нет датчика CO₂");
    public string KeysFirst => Pick("Enter the keys first", "请先输入密钥", "Hãy nhập khóa trước", "Спочатку введіть ключі", "Сначала введите ключи");
    public string KeysFirstText => Pick("The interval is changed through the Qingping cloud.", "间隔需通过 Qingping 云更改。", "Khoảng thời gian được đổi qua đám mây Qingping.", "Інтервал змінюється через хмару Qingping.", "Интервал меняется через облако Qingping.");
    public string IntervalChanged => Pick("Interval changed", "间隔已更改", "Đã đổi khoảng thời gian", "Інтервал змінено", "Интервал изменён");
    public string IntervalChangedText => Pick("The sensor applies it the next time it connects.", "传感器下次联网时生效。", "Cảm biến sẽ áp dụng ở lần kết nối tới.", "Датчик застосує його під час наступного з'єднання.", "Датчик применит его, когда в следующий раз выйдет на связь.");
    public string IntervalFailed => Pick("Could not change the interval", "无法更改间隔", "Không đổi được khoảng thời gian", "Не вдалося змінити інтервал", "Не удалось изменить интервал");
    public string DialogTitle => Pick("Sensor data over Wi-Fi", "通过 Wi-Fi 获取传感器数据", "Dữ liệu cảm biến qua Wi-Fi", "Дані датчика через Wi-Fi", "Данные датчика по Wi-Fi");
    public string DialogHelp => Pick("Sign in with the same account as in the phone app, open Access Management and copy the App Key and App Secret.",
        "使用与手机应用相同的账户登录，打开 Access Management，复制 App Key 和 App Secret。",
        "Đăng nhập bằng tài khoản dùng trong ứng dụng điện thoại, mở Access Management rồi sao chép App Key và App Secret.",
        "Увійдіть на сайт із тим самим акаунтом, що й у застосунку на телефоні, відкрийте Access Management і скопіюйте App Key та App Secret.",
        "Войдите на сайт с тем же аккаунтом, что и в приложении на телефоне, откройте Access Management и скопируйте App Key и App Secret.");
    public string OpenSite => Pick("Open developer.qingping.co", "打开 developer.qingping.co", "Mở developer.qingping.co", "Відкрити developer.qingping.co", "Открыть developer.qingping.co");
    public string CheckAndSave => Pick("Check and save", "验证并保存", "Kiểm tra và lưu", "Перевірити й зберегти", "Проверить и сохранить");
    public string FillBoth => Pick("Fill in both fields.", "请填写两个字段。", "Hãy điền cả hai ô.", "Заповніть обидва поля.", "Заполните оба поля.");
    public string Checking => Pick("Checking…", "正在验证…", "Đang kiểm tra…", "Перевіряю…", "Проверяю…");
}
