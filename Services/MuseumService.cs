using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using VirtualMuseum.Models;

namespace VirtualMuseum.Services;

public class MuseumService
{
    private readonly string path = Path.Combine(AppContext.BaseDirectory, "App_Data", "museum.json");
    private readonly PasswordHasher<Visitor> hasher = new();
    private readonly object sync = new();
    public List<Exhibit> Exhibits { get; private set; } = new();
    public List<Tour> Tours { get; private set; } = new();
    public List<Feedback> Feedbacks { get; private set; } = new();
    public List<Visitor> Visitors { get; private set; } = new();
    private const string AdminLogin = "admin";
    private const string AdminPassword = "Museum2026!";

    private class Data
    {
        public List<Exhibit> Exhibits { get; set; } = new();
        public List<Tour> Tours { get; set; } = new();
        public List<Feedback> Feedbacks { get; set; } = new();
        public List<Visitor> Visitors { get; set; } = new();
    }

    public MuseumService()
    {
        try
        {
            if (File.Exists(path))
            {
                var d = JsonSerializer.Deserialize<Data>(File.ReadAllText(path));
                if (d != null) { Exhibits = d.Exhibits ?? new(); Tours = d.Tours ?? new(); Feedbacks = d.Feedbacks ?? new(); Visitors = d.Visitors ?? new(); }
            }
        }
        catch { }
        // Миграция ранее сохранённой записи: заменяем недоступную ссылку карты локальной иллюстрацией.
        const string brokenMapUrl = "https://images.unsplash.com/photo-1524666041070-9fc7f5b5b4b4?auto=format&fit=crop&w=1000&q=85";
        var mapExhibit = Exhibits.FirstOrDefault(x => x.ImageUrl == brokenMapUrl);
        if (mapExhibit != null)
        {
            mapExhibit.ImageUrl = "/images/antique-map.svg";
            Save();
        }
        if (Exhibits.Count == 0) Seed();
        EnsureHallCollections();
        RefreshExhibitImages();
    }

    // Миграция старых данных: расширяем каждую тематическую зону до полноценной коллекции.
    private void EnsureHallCollections()
    {
        var additions = new[]
        {
            // Зал 01 — Древний мир
            new Exhibit { Title="Амулет скарабея", Museum="Музей древних цивилизаций", Category="Археология", Period="Около 1300 года до н. э.", Hall="Зал 01", Description="Небольшой защитный амулет в форме скарабея. В Древнем Египте жук символизировал возрождение, движение солнца и обновление жизни.", ImageUrl="/images/artifact-01-02.svg" },
            new Exhibit { Title="Керамический сосуд Нила", Museum="Музей древних цивилизаций", Category="Керамика", Period="XV век до н. э.", Hall="Зал 01", Description="Сосуд для хранения масел и благовоний. Форма и орнамент рассказывают о ремесленных традициях долины Нила.", ImageUrl="/images/artifact-01-03.svg" },
            new Exhibit { Title="Бронзовое зеркало", Museum="Музей древних цивилизаций", Category="Предметы быта", Period="XIII век до н. э.", Hall="Зал 01", Description="Полированная бронзовая поверхность служила зеркалом и одновременно считалась предметом статуса.", ImageUrl="/images/artifact-01-04.svg" },
            new Exhibit { Title="Погребальная фигурка ушебти", Museum="Музей древних цивилизаций", Category="Скульптура", Period="XII век до н. э.", Hall="Зал 01", Description="Небольшая фигурка, которую помещали в погребение как символ помощника в загробном мире.", ImageUrl="/images/artifact-01-05.svg" },
            new Exhibit { Title="Золотой пектораль", Museum="Музей древних цивилизаций", Category="Ювелирное искусство", Period="XIV век до н. э.", Hall="Зал 01", Description="Нагрудное украшение с геометрическим орнаментом демонстрирует мастерство древних ювелиров.", ImageUrl="/images/artifact-01-06.svg" },
            new Exhibit { Title="Папирус с иероглифами", Museum="Музей древних цивилизаций", Category="Письменность", Period="XI век до н. э.", Hall="Зал 01", Description="Фрагмент папируса показывает, как письменность помогала сохранять знания, ритуалы и хозяйственные записи.", ImageUrl="/images/artifact-01-07.svg" },
            new Exhibit { Title="Ритуальная масляная лампа", Museum="Музей древних цивилизаций", Category="Предметы быта", Period="XIII век до н. э.", Hall="Зал 01", Description="Керамическая лампа освещала помещения и использовалась во время домашних и храмовых обрядов.", ImageUrl="/images/artifact-01-08.svg" },

            // Зал 02 — Античность
            new Exhibit { Title="Бронзовая статуэтка", Museum="Галерея классического искусства", Category="Скульптура", Period="II век до н. э.", Hall="Зал 02", Description="Миниатюрная фигура показывает внимание античных мастеров к движению, равновесию и пластике.", ImageUrl="/images/artifact-02-02.svg" },
            new Exhibit { Title="Амфора с геометрическим узором", Museum="Галерея классического искусства", Category="Керамика", Period="VI век до н. э.", Hall="Зал 02", Description="Амфоры использовали для хранения и перевозки вина и масла. Орнамент помогал различать мастерские и стили.", ImageUrl="/images/artifact-02-03.svg" },
            new Exhibit { Title="Мраморный бюст", Museum="Галерея классического искусства", Category="Скульптура", Period="I век до н. э.", Hall="Зал 02", Description="Портретная пластика передавала не только черты лица, но и общественное положение человека.", ImageUrl="/images/artifact-02-04.svg" },
            new Exhibit { Title="Античная монета", Museum="Галерея классического искусства", Category="Нумизматика", Period="IV век до н. э.", Hall="Зал 02", Description="Монета служила средством обмена и носителем государственных символов и образов правителей.", ImageUrl="/images/artifact-02-05.svg" },
            new Exhibit { Title="Лавровый венок", Museum="Галерея классического искусства", Category="Ритуальные предметы", Period="I век", Hall="Зал 02", Description="Лавровый венок был знаком победы, почёта и признания в античной культуре.", ImageUrl="/images/artifact-02-06.svg" },
            new Exhibit { Title="Масляная лампа терракотовая", Museum="Галерея классического искусства", Category="Предметы быта", Period="II век", Hall="Зал 02", Description="Терракотовые светильники были распространены в домах и общественных пространствах античного мира.", ImageUrl="/images/artifact-02-07.svg" },
            new Exhibit { Title="Фрагмент мозаики", Museum="Галерея классического искусства", Category="Декоративное искусство", Period="III век", Hall="Зал 02", Description="Мозаика складывается из небольших цветных элементов и создаёт сложные орнаменты и изображения.", ImageUrl="/images/artifact-02-08.svg" },

            // Зал 03 — Живопись
            new Exhibit { Title="Пейзаж в голубых тонах", Museum="Галерея мирового искусства", Category="Живопись", Period="Конец XIX века", Hall="Зал 03", Description="Учебный экспонат знакомит с ролью цветовых контрастов и свободной живописной манеры.", ImageUrl="/images/artifact-03-02.svg" },
            new Exhibit { Title="Этюд с подсолнухами", Museum="Галерея мирового искусства", Category="Живопись", Period="1880-е годы", Hall="Зал 03", Description="Яркая цветочная композиция позволяет рассмотреть выразительность фактуры и насыщенного жёлтого цвета.", ImageUrl="/images/artifact-03-03.svg" },
            new Exhibit { Title="Портрет в профиль", Museum="Галерея мирового искусства", Category="Портрет", Period="Начало XX века", Hall="Зал 03", Description="Портретный этюд показывает, как линия силуэта и свет формируют характер образа.", ImageUrl="/images/artifact-03-04.svg" },
            new Exhibit { Title="Город после дождя", Museum="Галерея мирового искусства", Category="Пейзаж", Period="1905 год", Hall="Зал 03", Description="Отражения и размытые контуры передают атмосферу улицы после дождя.", ImageUrl="/images/artifact-03-05.svg" },
            new Exhibit { Title="Натюрморт с гранатами", Museum="Галерея мирового искусства", Category="Натюрморт", Period="Конец XIX века", Hall="Зал 03", Description="Композиция знакомит с балансом предметов, цветовых пятен и направленного света.", ImageUrl="/images/artifact-03-06.svg" },
            new Exhibit { Title="Абстрактная композиция", Museum="Галерея мирового искусства", Category="Абстракция", Period="1920-е годы", Hall="Зал 03", Description="Геометрические формы и ритм линий становятся самостоятельным языком художественного высказывания.", ImageUrl="/images/artifact-03-07.svg" },
            new Exhibit { Title="Графический пейзаж", Museum="Галерея мирового искусства", Category="Графика", Period="1910 год", Hall="Зал 03", Description="Работа демонстрирует выразительные возможности штриха, контраста и пустого пространства.", ImageUrl="/images/artifact-03-08.svg" },

            // Зал 04 — Наука и техника
            new Exhibit { Title="Морская астролябия", Museum="Музей науки и техники", Category="Приборы", Period="XVII век", Hall="Зал 04", Description="Навигационный прибор помогал определять положение небесных тел и ориентироваться в море.", ImageUrl="/images/artifact-04-02.svg" },
            new Exhibit { Title="Карманные механические часы", Museum="Музей науки и техники", Category="Часовое дело", Period="XVIII век", Hall="Зал 04", Description="Компактный механизм демонстрирует развитие точной механики и миниатюрных деталей.", ImageUrl="/images/artifact-04-03.svg" },
            new Exhibit { Title="Латунный микроскоп", Museum="Музей науки и техники", Category="Оптика", Period="XIX век", Hall="Зал 04", Description="Оптический прибор расширил возможности наблюдения за микроскопическими объектами.", ImageUrl="/images/artifact-04-04.svg" },
            new Exhibit { Title="Ранний телеграфный ключ", Museum="Музей науки и техники", Category="Связь", Period="XIX век", Hall="Зал 04", Description="Устройство использовалось для передачи сообщений с помощью электрических сигналов.", ImageUrl="/images/artifact-04-05.svg" },
            new Exhibit { Title="Модель паровой машины", Museum="Музей науки и техники", Category="Механика", Period="XIX век", Hall="Зал 04", Description="Модель показывает принцип преобразования тепловой энергии в механическую работу.", ImageUrl="/images/artifact-04-06.svg" },
            new Exhibit { Title="Компас мореплавателя", Museum="Музей науки и техники", Category="Навигация", Period="XVIII век", Hall="Зал 04", Description="Магнитная стрелка помогала определять направление и прокладывать морские маршруты.", ImageUrl="/images/artifact-04-07.svg" },
            new Exhibit { Title="Логарифмическая линейка", Museum="Музей науки и техники", Category="Математика", Period="XX век", Hall="Зал 04", Description="Механический вычислительный инструмент ускорял выполнение умножения, деления и других операций.", ImageUrl="/images/artifact-04-08.svg" },

            // Зал 05 — Декоративное искусство
            new Exhibit { Title="Фарфоровая чаша", Museum="Музей декоративного искусства", Category="Керамика", Period="XVIII век", Hall="Зал 05", Description="Тонкая роспись и форма предмета демонстрируют соединение практического назначения и художественного декора.", ImageUrl="/images/artifact-05-02.svg" },
            new Exhibit { Title="Вышитое панно", Museum="Музей декоративного искусства", Category="Текстиль", Period="XIX век", Hall="Зал 05", Description="Орнамент и техника вышивки отражают региональные традиции и мастерство рукодельниц.", ImageUrl="/images/artifact-05-03.svg" },
            new Exhibit { Title="Резная шкатулка", Museum="Музей декоративного искусства", Category="Резьба", Period="XVII век", Hall="Зал 05", Description="Декоративная резьба превращает предмет хранения в самостоятельное произведение ремесленного искусства.", ImageUrl="/images/artifact-05-04.svg" },
            new Exhibit { Title="Стеклянный флакон", Museum="Музей декоративного искусства", Category="Стекло", Period="XIX век", Hall="Зал 05", Description="Цветное стекло и плавные формы демонстрируют особенности художественной обработки материала.", ImageUrl="/images/artifact-05-05.svg" },
            new Exhibit { Title="Ковровый орнамент", Museum="Музей декоративного искусства", Category="Текстиль", Period="XIX век", Hall="Зал 05", Description="Повторяющиеся геометрические мотивы создают ритм и передают символику традиционного орнамента.", ImageUrl="/images/artifact-05-06.svg" },
            new Exhibit { Title="Серебряный кубок", Museum="Музей декоративного искусства", Category="Металл", Period="XVIII век", Hall="Зал 05", Description="Гравировка и чеканка показывают декоративные техники обработки драгоценных металлов.", ImageUrl="/images/artifact-05-07.svg" },
            new Exhibit { Title="Декоративная брошь", Museum="Музей декоративного искусства", Category="Ювелирное искусство", Period="Начало XX века", Hall="Зал 05", Description="Брошь объединяет функцию украшения с выразительной композицией камней и металла.", ImageUrl="/images/artifact-05-08.svg" },

            // Зал 06 — Исторические документы
            new Exhibit { Title="Атлас мореплавателя", Museum="Музей географических открытий", Category="Документы", Period="XVII век", Hall="Зал 06", Description="Сборник карт и навигационных заметок отражает развитие географических представлений и морских маршрутов.", ImageUrl="/images/artifact-06-02.svg" },
            new Exhibit { Title="Письмо путешественника", Museum="Музей географических открытий", Category="Рукописи", Period="XVIII век", Hall="Зал 06", Description="Личное письмо сохраняет наблюдения о маршруте, природе и встречах во время путешествия.", ImageUrl="/images/artifact-06-03.svg" },
            new Exhibit { Title="Гравированная карта побережья", Museum="Музей географических открытий", Category="Картография", Period="XVII век", Hall="Зал 06", Description="Карта объединяет сведения мореплавателей и картографов о береговой линии и портах.", ImageUrl="/images/artifact-06-04.svg" },
            new Exhibit { Title="Печать торговой гильдии", Museum="Музей географических открытий", Category="Документы", Period="XVIII век", Hall="Зал 06", Description="Печать подтверждала подлинность документов и принадлежность к торговому объединению.", ImageUrl="/images/artifact-06-05.svg" },
            new Exhibit { Title="Судовой журнал", Museum="Музей географических открытий", Category="Рукописи", Period="XIX век", Hall="Зал 06", Description="Записи капитана фиксировали курс, погоду, события плавания и навигационные наблюдения.", ImageUrl="/images/artifact-06-06.svg" },
            new Exhibit { Title="Старинный глобус", Museum="Музей географических открытий", Category="Картография", Period="XIX век", Hall="Зал 06", Description="Глобус показывает представления своей эпохи о форме Земли, материках и океанах.", ImageUrl="/images/artifact-06-07.svg" },
            new Exhibit { Title="Архивная фотография порта", Museum="Музей географических открытий", Category="Фотография", Period="Конец XIX века", Hall="Зал 06", Description="Фотография документирует развитие портовой инфраструктуры и морской торговли.", ImageUrl="/images/artifact-06-08.svg" }
        };

        var changed = false;
        foreach (var item in additions)
        {
            if (Exhibits.Any(x => x.Title.Equals(item.Title, StringComparison.OrdinalIgnoreCase))) continue;
            item.Id = Exhibits.Count == 0 ? 1 : Exhibits.Max(x => x.Id) + 1;
            Exhibits.Add(item);
            changed = true;
        }
        if (changed) Save();
    }

    // Назначаем каждому из 48 экспонатов отдельную локальную фотографию.
    // Изображения находятся в wwwroot/images и не требуют доступа к интернету.
    private void RefreshExhibitImages()
    {
        foreach (var hallGroup in Exhibits
            .Where(e => !string.IsNullOrWhiteSpace(e.Hall))
            .GroupBy(e => e.Hall))
        {
            var hallNumber = hallGroup.Key.Replace("Зал ", "").Trim();
            if (!int.TryParse(hallNumber, out var hallIndex) || hallIndex is < 1 or > 6)
                continue;

            var position = 0;
            foreach (var exhibit in hallGroup.OrderBy(e => e.Id))
            {
                position++;
                if (position > 8) continue;
                exhibit.ImageUrl = $"/images/artifact-{hallIndex:00}-{position:00}.jpg";
            }
        }

        Save();
    }

    private void Save()
    {
        lock (sync)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var temp = path + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(new Data { Exhibits = Exhibits, Tours = Tours, Feedbacks = Feedbacks, Visitors = Visitors }, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temp, path, true);
        }
    }

    private void Seed()
    {
        Exhibits = new()
        {
            new(){Id=1,Title="Золотая маска",Museum="Музей древних цивилизаций",Category="Археология",Period="XIV век до н. э.",Hall="Зал 01",Description="Ритуальная маска — свидетельство мастерства древних ювелиров и представлений о вечной жизни.",ImageUrl="https://images.unsplash.com/photo-1561214115-f2f134cc4912?auto=format&fit=crop&w=1000&q=85"},
            new(){Id=2,Title="Мраморная скульптура",Museum="Галерея классического искусства",Category="Скульптура",Period="I век",Hall="Зал 02",Description="Античная пластика соединяет идеальные пропорции с выразительной передачей движения.",ImageUrl="https://images.unsplash.com/photo-1579783902614-a3fb3927b6a5?auto=format&fit=crop&w=1000&q=85"},
            new(){Id=3,Title="Звёздная ночь",Museum="Галерея мирового искусства",Category="Живопись",Period="1889 год",Hall="Зал 03",Description="Экспозиция о цвете, композиции и эмоциональном языке живописи постимпрессионизма.",ImageUrl="https://images.unsplash.com/photo-1577083552431-6e5fd01aa342?auto=format&fit=crop&w=1000&q=85"},
            new(){Id=4,Title="Механические часы",Museum="Музей науки и техники",Category="Техника",Period="XVIII век",Hall="Зал 04",Description="Сложный механизм демонстрирует развитие точной механики и измерения времени.",ImageUrl="https://images.unsplash.com/photo-1508057198894-247b23fe5ade?auto=format&fit=crop&w=1000&q=85"},
            new(){Id=5,Title="Керамическая ваза",Museum="Музей декоративного искусства",Category="Декоративное искусство",Period="XII век",Hall="Зал 05",Description="Предмет раскрывает традиции орнамента и ремесленного производства.",ImageUrl="https://images.unsplash.com/photo-1578749556568-bc2c40e68b61?auto=format&fit=crop&w=1000&q=85"},
            new(){Id=6,Title="Старинная карта",Museum="Музей географических открытий",Category="Документы",Period="XVII век",Hall="Зал 06",Description="Карта как исторический источник отражает географические знания своей эпохи.",ImageUrl="/images/antique-map.svg"}
        };
        Tours = new()
        {
            new(){Id=1,Title="Путешествие сквозь эпохи",Museum="Музей древних цивилизаций",Duration=35,Description="Знакомство с предметами, рассказывающими о жизни древних обществ.",ImageUrl=Exhibits[0].ImageUrl},
            new(){Id=2,Title="Искусство видеть",Museum="Галерея мирового искусства",Duration=45,Description="Маршрут по художественным направлениям и выразительным средствам.",ImageUrl=Exhibits[2].ImageUrl},
            new(){Id=3,Title="Изобретая будущее",Museum="Музей науки и техники",Duration=25,Description="История инженерной мысли и научных открытий.",ImageUrl=Exhibits[3].ImageUrl}
        };
        Save();
    }

    public Visitor RegisterVisitor(string name, string email, string login, string password)
    {
        name = name.Trim(); email = email.Trim(); login = login.Trim();
        if (name.Length < 2 || name.Length > 50) throw new ArgumentException("Имя должно содержать от 2 до 50 символов.");
        if (!email.Contains('@') || email.Length > 120) throw new ArgumentException("Введите корректный адрес электронной почты.");
        if (login.Length < 4 || login.Length > 30 || login.Any(char.IsWhiteSpace)) throw new ArgumentException("Логин: от 4 до 30 символов, без пробелов.");
        if (password.Length < 8 || password.Length > 100) throw new ArgumentException("Пароль должен содержать не менее 8 символов.");
        lock (sync)
        {
            if (Visitors.Any(v => v.Login.Equals(login, StringComparison.OrdinalIgnoreCase))) throw new ArgumentException("Этот логин уже занят.");
            if (Visitors.Any(v => v.Email.Equals(email, StringComparison.OrdinalIgnoreCase))) throw new ArgumentException("Этот e-mail уже зарегистрирован.");
            var v = new Visitor { Id = Visitors.Count == 0 ? 1 : Visitors.Max(x => x.Id) + 1, Name = name, Email = email, Login = login };
            v.PasswordHash = hasher.HashPassword(v, password);
            Visitors.Add(v); Save(); return v;
        }
    }

    public Visitor LoginVisitor(string login, string password)
    {
        lock (sync)
        {
            var v = Visitors.FirstOrDefault(x => x.Login.Equals(login.Trim(), StringComparison.OrdinalIgnoreCase));
            if (v == null || hasher.VerifyHashedPassword(v, v.PasswordHash, password) == PasswordVerificationResult.Failed)
                throw new ArgumentException("Неверный логин или пароль.");
            return v;
        }
    }

    public Visitor? GetVisitor(int id) { lock (sync) return Visitors.FirstOrDefault(x => x.Id == id); }
    public bool IsAdmin(string login, string password) => login == AdminLogin && password == AdminPassword;

    public void ToggleFavorite(int visitorId, int exhibitId)
    {
        lock (sync)
        {
            var v = GetVisitor(visitorId) ?? throw new ArgumentException("Войдите в аккаунт.");
            if (!Exhibits.Any(x => x.Id == exhibitId)) throw new ArgumentException("Экспонат не найден.");
            if (v.FavoriteExhibitIds.Contains(exhibitId)) v.FavoriteExhibitIds.Remove(exhibitId);
            else v.FavoriteExhibitIds.Add(exhibitId);
            Save();
        }
    }

    public void MarkExhibitVisited(int visitorId, int exhibitId)
    {
        lock (sync)
        {
            var v = GetVisitor(visitorId) ?? throw new ArgumentException("Войдите в аккаунт, чтобы сохранять прогресс посещения.");
            if (!Exhibits.Any(x => x.Id == exhibitId)) throw new ArgumentException("Экспонат не найден.");
            if (!v.VisitedExhibitIds.Contains(exhibitId)) v.VisitedExhibitIds.Add(exhibitId);
            Save();
        }
    }

    public void PlanTour(int visitorId, int tourId)
    {
        lock (sync)
        {
            var v = GetVisitor(visitorId) ?? throw new ArgumentException("Войдите в аккаунт, чтобы составить личный план.");
            if (!Tours.Any(x => x.Id == tourId)) throw new ArgumentException("Экскурсия не найдена.");
            if (!v.PlannedTourIds.Contains(tourId)) v.PlannedTourIds.Add(tourId);
            Save();
        }
    }

    public void CancelTour(int visitorId, int tourId)
    {
        lock (sync) { var v = GetVisitor(visitorId); if (v != null) { v.PlannedTourIds.Remove(tourId); Save(); } }
    }

    public void AddFeedback(Feedback x)
    {
        if (x.VisitorId <= 0 || GetVisitor(x.VisitorId) == null) throw new ArgumentException("Для отзыва необходимо войти в аккаунт.");
        if (x.Rating is < 1 or > 5) throw new ArgumentException("Оценка должна быть от 1 до 5.");
        x.Message = x.Message.Trim();
        if (x.Message.Length < 5 || x.Message.Length > 1000) throw new ArgumentException("Отзыв должен содержать от 5 до 1000 символов.");
        var visitor = GetVisitor(x.VisitorId)!;
        x.Name = visitor.Name; x.Id = Feedbacks.Count == 0 ? 1 : Feedbacks.Max(f => f.Id) + 1; x.Date = DateTime.Now;
        lock (sync) { Feedbacks.Insert(0, x); Save(); }
    }

    public void AddExhibit(Exhibit x)
    {
        ValidateExhibit(x);
        lock (sync) { x.Id = Exhibits.Count == 0 ? 1 : Exhibits.Max(e => e.Id) + 1; Exhibits.Add(x); Save(); }
    }
    public void RemoveExhibit(int id) { lock (sync) { Exhibits.RemoveAll(x => x.Id == id); foreach (var v in Visitors) v.FavoriteExhibitIds.Remove(id); Save(); } }
    public void AddTour(Tour x)
    {
        if (string.IsNullOrWhiteSpace(x.Title) || x.Title.Length > 100 || x.Duration is < 5 or > 600) throw new ArgumentException("Укажите название тура и длительность от 5 до 600 минут.");
        lock (sync) { x.Id = Tours.Count == 0 ? 1 : Tours.Max(t => t.Id) + 1; Tours.Add(x); Save(); }
    }
    public void RemoveTour(int id) { lock (sync) { Tours.RemoveAll(x => x.Id == id); foreach (var v in Visitors) v.PlannedTourIds.Remove(id); Save(); } }
    private static void ValidateExhibit(Exhibit x)
    {
        if (string.IsNullOrWhiteSpace(x.Title) || x.Title.Length > 100) throw new ArgumentException("Название экспоната обязательно (до 100 символов).");
        if (string.IsNullOrWhiteSpace(x.Category) || string.IsNullOrWhiteSpace(x.Hall)) throw new ArgumentException("Укажите категорию и зал.");
        if (x.Description.Length > 1500) throw new ArgumentException("Описание слишком длинное.");
        if (!string.IsNullOrWhiteSpace(x.ImageUrl))
        {
            var localImage = x.ImageUrl.StartsWith("/images/", StringComparison.OrdinalIgnoreCase) && !x.ImageUrl.Contains("..", StringComparison.Ordinal);
            var remoteImage = Uri.TryCreate(x.ImageUrl, UriKind.Absolute, out var imageUri) && imageUri.Scheme == Uri.UriSchemeHttps;
            if (!localImage && !remoteImage)
                throw new ArgumentException("Укажите HTTPS-ссылку или путь к локальному изображению вида /images/file.svg.");
        }
    }
}
