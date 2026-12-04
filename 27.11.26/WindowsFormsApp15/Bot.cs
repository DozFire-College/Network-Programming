using System;

namespace WindowsFormsApp15
{
    public static class Bot
    {
        static Random rnd = new Random();

        static string[] phrases =
        {
            "Привет!",
            "Как дела?",
            "Отлично, а у тебя?",
            "Что нового?",
            "Интересно...",
            "Расскажи подробнее",
            "Понятно",
            "Согласен",
            "Не уверен в этом",
            "Сегодня хорошая погода",
            "Чем занимаешься?",
            "Я учу сетевое программирование",
            "Ха-ха, смешно",
            "Может быть",
            "Bye"
        };

        public static string Answer()
        {
            return phrases[rnd.Next(phrases.Length)];
        }
    }
}
