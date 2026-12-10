using System;
using System.Collections.Generic;

namespace Lab2_OOP
{
    //Класс для реализации узла стека
    public class SNode
    {
        public int Value;
        public SNode Next;

        //Конструктор
        public SNode(int value, SNode next = null)
        {
            Value = value; //Содержимое узла
            Next = next; //Указатель на следующий узел
        }
    }

    //Класс для реализации стека
    public class Stack
    {
        private SNode Top; //Вершина стека
        public int Count { get; private set; }

        //Индексатор
        public int this[int idx]
        {
            get
            {
                //Идем к элементу от вершины
                SNode curr = Top;
                for (int i = 0; i < idx && curr != null; i++)
                    curr = curr.Next;
                if (curr == null)
                    throw new IndexOutOfRangeException();
                return curr.Value;
            }
        }

        //Конструктор по умолчанию
        public Stack()
        {
            Top = null;
            Count = 0;
        }

        //Конструктор с узлом
        public Stack(SNode top)
        {
            Top = top;
            while (top != null)
            {
                Count++;
                top = top.Next;
            }
        }

        //Конструктор копирования
        public Stack(Stack other)
        {
            if (other == null || other.Top == null)
                throw new ArgumentNullException("Копируемый стек равен null");

            //Создаем временный список и переписываем туда стек
            List<int> temp = new List<int>();
            SNode curr = other.Top;
            while (curr != null)
            {
                temp.Add(curr.Value);
                curr = curr.Next;
            }
            temp.Reverse(); //Переворачиваем список
            //Заполняем стек
            foreach (var val in temp)
            {
                Top = new SNode(val, Top);
                Count++;
            }
        }

        //Перегрузка арифметической операции +
        public static Stack operator +(Stack stack, int item)
        {
            Stack newStack = new Stack(); //Новый стек
            newStack.Top = new SNode(item, stack.Top); //Прикрепление новой вершины
            newStack.Count = stack.Count + 1;
            return newStack;
        }

        //Перегрузка арифметической операции -
        public static Stack operator --(Stack stack)
        {
            if (stack.Top == null)
                return stack;
            Stack newStack = new Stack(); //Новый стек
            newStack.Top = stack.Top.Next; //Назначение следующего элемента вершиной
            newStack.Count = stack.Count - 1;
            return newStack;
        }

        //Перегрузка операции true
        public static bool operator true(Stack stack)
        {
            return stack.Top == null;
        }

        //Перегрузка операции false
        public static bool operator false(Stack stack)
        {
            return stack.Top != null;
        }

        //Перегрузка операции >
        public static bool operator >(Stack stack1, Stack stack2)
        {
            if (stack1 == null || stack2 == null)
                throw new ArgumentNullException("Один из стеков равен null");

            if (stack1.Top == null)
                throw new ArgumentNullException("Нечего копировать");

            //Создаем временный список и переписываем туда стек
            List<int> temp = new List<int>();
            SNode curr = stack1.Top;
            while (curr != null)
            {
                temp.Add(curr.Value);
                curr = curr.Next;
            }
            temp.Sort(); //Сортируем список
            temp.Reverse(); //Переворачиваем список

            //Заполняем стек
            stack2.Count = 0;
            foreach (var val in temp)
            {
                stack2.Top = new SNode(val, stack2.Top);
                stack2.Count++;
            }
            return true;
        }

        //Перегрузка операции <
        public static bool operator <(Stack stack1, Stack stack2)
        {
            if (stack2 == null || stack1 == null)
                throw new ArgumentNullException("Один из стеков равен null");

            if (stack2.Top == null)
                throw new ArgumentNullException("Нечего копировать");

            //Создаем временный список и переписываем туда стек
            List<int> temp = new List<int>();
            SNode curr = stack2.Top;
            while (curr != null)
            {
                temp.Add(curr.Value);
                curr = curr.Next;
            }
            temp.Sort(); //Сортируем список
            temp.Reverse(); //Переворачиваем список

            //Заполняем стек
            stack1.Count = 0;
            foreach (var val in temp)
            {
                stack1.Top = new SNode(val, stack1.Top);
                stack1.Count++;
            }
            return true;
        }

        //Метод для строкового представления
        public override string ToString()
        {
            if (Top == null)
                return "Стек пуст";

            List<int> items = new List<int>();
            for (SNode curr = Top; curr != null; curr = curr.Next)
                items.Add(curr.Value);
            return string.Join(" -> ", items);
        }
    }

    //Статический класс с методами расширения
    public static class Extensions
    {
        //Метод для подсчета количества предложений в строке
        public static int SentenceCount(this string str)
        {
            //Если пустая строка
            if (string.IsNullOrWhiteSpace(str))
                return 0;

            int count = 0;
            bool trailingText = false; //остаточный текст

            for (int i = 0; i < str.Length; i++)
            {
                char c = str[i];
                if (c == '.' || c == '!' || c == '?')
                {
                    //Многоточие
                    if (c == '.' && i + 1 < str.Length && str[i + 1] == '.')
                        // Пропускаем все остальные точки в многоточии
                        while (i + 1 < str.Length && str[i + 1] == '.')
                            i++;
                    count++;
                    trailingText = false;
                }
                else if (!char.IsWhiteSpace(c))
                    trailingText = true;
            }

            //Засчитываем остаточный тест как предложение
            if (trailingText)
                count++;

            return count;
        }

        //Метод для определения среднего элемента стека
        public static int Middle(this Stack stack)
        {
            if (stack == null)
                throw new ArgumentNullException("Стек равен null");

            if (stack.Count == 0)
                throw new InvalidOperationException("Стек пуст, невозможно определить средний элемент");

            int middleIdx = (stack.Count - 1) / 2; //для четного count будет выбран элемент левее
            return stack[middleIdx];

        }
    }

    //Интерфейс, определяющий контракт: объекты обязаны выдавать информацию о показе
    public interface IBroadcastable
    {
        string GetBroadcastInfo();
    }

    //Класс для режиссера
    public class Director
    {
        public string FullName { get; set; } //полное имя
        public int ExperienceYears { get; set; } //стаж работы в годах

        //Конструктор
        public Director(string fullName, int experienceYears)
        {
            FullName = string.IsNullOrWhiteSpace(fullName) ? "Не указано" : fullName;
            ExperienceYears = Math.Max(0, experienceYears);
        }

        //Переопределение унаследованных от object методов
        //Проверка на равенство
        public override bool Equals(object obj)
        {
            //Проверка типа
            if (obj is not Director other)
                return false;

            return FullName == other.FullName && ExperienceYears == other.ExperienceYears;
        }

        //Получение хэша - теперь объекты с одинаковыми данными будут иметь одинаковые хэши
        public override int GetHashCode()
        {
            return HashCode.Combine(FullName, ExperienceYears);
        }

        //Переопределение метода строкового представления
        public override string ToString()
        {
            return ($"Режиссер: {FullName}, стаж: {ExperienceYears} лет");
        }
    }

    //Базовый абстрактный класс
    public abstract class TVProgram : IBroadcastable
    {
        public string Title { get; set; } //название
        public int Duration { get; set; } //длительность в минутах
        public Director ProgramDirector{ get; set; } //режиссер

        //Конструктор
        protected TVProgram(string title, int duration, Director director)
        {
            Title = string.IsNullOrWhiteSpace(title) ? "Без названия" : title;
            Duration = Math.Max(0, duration);
            ProgramDirector = director ?? new Director("Не указан", 0);
        }

        //Реализация контракта: информация об эфире
        public virtual string GetBroadcastInfo()
        {
            return $"Эфир: \"{Title}\" ({Duration} мин.)";
        }

        //Переопределение метода строкового представления
        public override string ToString()
        {
            return $"Название: {Title}, длительность, {Duration} мин., режиссер: {ProgramDirector.FullName ?? "-"}";
        }

    }

    //Класс для новостей
    public class NewsProgram : TVProgram
    {
        public string Topic { get; set; } //тема выпуска
        public bool IsBreaking { get; set; } //срочность

        //Конструктор
        public NewsProgram(string title, int duration, Director director, string topic, bool isBreaking)
            : base (title, duration, director)
        {
            Topic = string.IsNullOrWhiteSpace(topic) ? "Общие новости" : topic;
            IsBreaking = isBreaking;
        }

        //Реализация контракта: информация об эфире
        public override string GetBroadcastInfo()
        {
            string prefix = IsBreaking ? "[СРОЧНО]" : "[НОВОСТИ]";
            return $"{prefix} {Title} - тема: {Topic} ({Duration} мин.)";
        }

        //Переопределение метода строкового представления
        public override string ToString()
        {
            return $"{base.ToString()}, тема: {Topic}, экстренный: {(IsBreaking ? "да" : "нет")}";
        }
    }

    //Класс для рекламы
    public class Advertisement : TVProgram
    {
        public string Advertiser { get; set; } //рекламодатель
        public int PricePerMinute { get; set; } //стоимость за минуту

        //Конструктор
        public Advertisement(string title, int duration, Director director, string advertiser, int pricePerMinute)
            : base (title, duration, director)
        {
            Advertiser = string.IsNullOrWhiteSpace(advertiser) ? "не указан" : advertiser;
            PricePerMinute = Math.Max(0, pricePerMinute);
        }

        //Реализация контракта: информация об эфире
        public override string GetBroadcastInfo()
        {
            return $"[РЕКЛАМА] \"{Title}\" от \"{Advertiser}\" ({Duration} мин.)";
        }

        //Переоопределение метода строкового представления
        public override string ToString()
        {
            return $"{base.ToString()}, рекламодатель: {Advertiser}, цена за минуту: {PricePerMinute}";
        }
    }

    //Класс для фильма
    public class Movie : TVProgram
    {
        public string Genre { get; set; } //жанр
        public DateTime ReleaseDate { get; set; } //дата выхода

        //Конструктор
        public Movie(string title, int duration, Director director, string genre, DateTime releaseDate)
            : base(title, duration, director)
        {
            Genre = genre;
            ReleaseDate = releaseDate;
        }

        //Реализация контракта: информация об эфире
        public override string GetBroadcastInfo()
        {
            return $"[КИНО] \"{Title}\" ({ReleaseDate:dd.MM.yyyy}, {Genre}) - {Duration} мин.";
        }

        //Переопределение метода строкового представления
        public override string ToString()
        {
            return $"{base.ToString()}, жанр: {Genre}, дата выхода: {ReleaseDate:dd.MM.yyyy}";
        }
    }

    //Класс для художественного фильма
    public class FeatureFilm : Movie
    {
        public List<string> LeadActors { get; set; } //в главных ролях
        public int Budget { get; set; } //бюджет в долларах

        //Конструктор
        public FeatureFilm(string title, int duration, Director director, string genre, DateTime releaseDate, List<string> leadActors, int budget)
            : base (title, duration, director, genre, releaseDate)
        {
            LeadActors = leadActors;
            Budget = budget;
        }

        //Реализация контракта: информация об эфире
        public override string GetBroadcastInfo()
        {
            string leadActors = LeadActors != null && LeadActors.Count > 0 ? string.Join(", ", LeadActors) : "не указаны";
            return $"[ХУД. ФИЛЬМ] \"{Title}\" в гл. ролях: {leadActors} ({ReleaseDate:dd.MM.yyyy}) - {Duration} мин.";
        }

        //Переопределения метода строкового представления
        public override string ToString()
        {
            string leadActors = LeadActors != null && LeadActors.Count > 0 ? string.Join(", ", LeadActors) : "не указаны";
            return $"{base.ToString()}, в главных ролях: {leadActors}";
        }
    }

    //Бесплодный класс для мультфильма
    public sealed class Cartoon : Movie
    {
        public string Studio { get; set; } //студия
        public int AgeRating { get; set; } //возврастной рейтинг

        public Cartoon(string title, int duration, Director director, string genre, DateTime releaseDate, string studio, int ageRating)
            : base(title, duration, director, genre, releaseDate)
        {
            Studio = studio ?? "Не указана";
            AgeRating = Math.Max(0, ageRating);
        }

        //Реализация контракта: информация об эфире
        public override string GetBroadcastInfo()
        {
            return $"[МУЛЬТФИЛЬМ {AgeRating}+] \"{Title}\" ({Studio}, {ReleaseDate:dd.MM.yyyy}) - {Duration} мин.";
        }

        //Переопределения метода строкового представления
        public override string ToString()
        {
            return $"{base.ToString()}, студия: {Studio}, возврастной рейтинг: {AgeRating}+";
        }
    }



    class Program
    {
        static void Main()
        {
            Console.BackgroundColor = ConsoleColor.White;
            Console.ForegroundColor = ConsoleColor.Black;

            while (true)
            {
                Console.Clear();
                Console.WriteLine("ЛАБОРАТОРНАЯ РАБОТА #2");
                Console.WriteLine("1. Часть 1 - Проверка работы стека");
                Console.WriteLine("2. Часть 1 - Проверка работы методов расширения");
                Console.WriteLine("3. Часть 2 - Демонстрация работы иерархии классов");
                Console.Write("Ваш выбор: ");

                string choice = Console.ReadLine();
                
                switch (choice)
                {
                    case "1": Task1(); break;
                    case "2": Task2(); break;
                    case "3": Task3(); break;
                    case "0": return;
                    default: break;
                }

            }

        }

        static void Task1()
        {
            Console.Clear();
            Console.WriteLine("ЧАСТЬ 1 - ПРОВЕРКА РАБОТЫ СТЕКА");
            Console.WriteLine("Создание стека");
            SNode node = new SNode(10);
            Stack stack1 = new Stack(node);
            Console.WriteLine($"Текущий стек: {stack1}");

            Console.WriteLine("\nДобавление элементов в стек");
            for (int i = 20; i <= 60; i += 10)
            {
                stack1 += i;
                Console.WriteLine($"Добавлено: {i}");
            }
            Console.WriteLine($"Стек после добавления: {stack1}");

            Console.WriteLine("\nИзвлечение элементов из стека");
            int pop = 3;
            for (int i = 0; i < 3; i++)
                stack1--;
            Console.WriteLine($"Извлечено элементов из стека: {pop}");
            Console.WriteLine($"Стек после извлечения: {stack1}");

            Console.WriteLine("\nКопирование стека");
            Stack stack2 = new Stack();
            if (stack1 > stack2)
                Console.WriteLine("Стек успешно скопирован");
            Console.WriteLine($"Скопированный и отсортированный стек: {stack2}");

            Console.WriteLine("\nПроверка, пустой ли стек");
            Console.WriteLine($"Проверяемый стек: {stack2}");
            if (stack2)
                Console.WriteLine("Стек пуст");
            else
                Console.WriteLine("Стек не пуст");
            Pause();
        }

        static void Task2()
        {
            Console.Clear();
            Console.WriteLine("ЧАСТЬ 1 - ПРОВЕРКА РАБОТЫ МЕТОДОВ РАСШИРЕНИЯ");

            string str = "Мы с Сергеем делали лабораторную работу. Она была непростая. Но мы ее сделали"; //Ожидаемое количество предложений: 3

            Console.WriteLine($"Проверяемая строка:\n{str}");
            Console.WriteLine($"Количество предложений: {str.SentenceCount()}");

            //Создаем и заполняем стек
            Stack stack = new Stack();
            for (int i = 10; i <= 70; i += 10)
                stack += i;

            Console.WriteLine($"Проверяемый стек: {stack}");
            Console.WriteLine($"Средний элемент стека: {stack.Middle()}");

            Pause();
        }

        static void Task3()
        {
            Console.Clear();
            Console.WriteLine("ЧАСТЬ 2 - ДЕМОНСТРАЦИЯ РАБОТЫ ИЕРАРХИИ КЛАССОВ");

            //Создаем объекты класса Director
            Director dir1 = new Director("Алексей Смирнов", 12);
            Director dir2 = new Director("Елена Волкова", 7);
            Director dir2Clone = new Director("Елена Волкова", 7);
            Director dir3 = new Director("Хаяо Миядзаки", 45);
            Director unknownDir = new Director(null, -3); //имя неизвестно, стаж 0 лет

            //Вывод объектов класса Director
            Console.WriteLine($"Информация о режиссерах:");
            Console.WriteLine($" 1) {dir1}");
            Console.WriteLine($" 2) {dir2}");
            Console.WriteLine($" 3) {dir3}");
            Console.WriteLine($" 4) {unknownDir}");
            if (dir2.Equals(dir2Clone) && (dir2.GetHashCode() == dir2Clone.GetHashCode()))
                Console.WriteLine("Проверка переопределения методов Equals и GetHashCode прошла успешно");

            //Создание и заполнение массива объектов
            TVProgram[] programs = new TVProgram[]
            {
                new NewsProgram("Вечерний выпуск", 30, dir1, "Технологии", false),
                new NewsProgram("Срочные новости", 15, dir2, null, true),
                new Advertisement("Скидки сезона", 5, unknownDir, "ТехноМир", 3000),
                new Movie("Ночной поезд", 105, dir1, "Драма", new DateTime(2025, 10, 14)),
                new FeatureFilm("Город ветров", 125, dir2, "Триллер", new DateTime(2020, 2, 20), new List<string>{"Сергей Семёнов", "Семён Сергеев"}, 15000000),
                new Cartoon("Ходячий замок", 119, dir3, "Фэнтези, мелодрама, приключения", new DateTime(2004, 9, 5), "Ghibli", 12)
            };

            //Проверка работы GetBroadCastInfo() и ToString()
            int i = 1;
            Console.WriteLine("\nИнформация об эфире и строковое представление:");
            foreach (TVProgram program in programs)
            {
                Console.WriteLine($" {i}) {program.GetBroadcastInfo()}");
                Console.WriteLine($"   ToString(): {program}");
                i += 1;
            }

            Pause();
        }

        static void Pause()
        {
            Console.WriteLine("\nДля продолжения нажмите любую клавишу...");
            Console.ReadKey();
        }
    }
}

