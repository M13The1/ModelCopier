using System;
using System.Collections.Generic;

namespace ModelCopier.Services
{
    public record QuoteItem(string Text, string Author, string Category);

    /// <summary>
    /// Database of 100 popular, inspiring quotes on engineering, craftsmanship,
    /// architecture, innovation, and perseverance. Randomly chosen on replication completion.
    /// </summary>
    public static class QuoteService
    {
        private static readonly Random _rng = new();
        private static int _lastIndex = -1;

        public static readonly IReadOnlyList<QuoteItem> Database = new List<QuoteItem>
        {
            new("Simplicity is the ultimate sophistication.", "Leonardo da Vinci", "Design"),
            new("The present is theirs; the future, for which I really worked, is mine.", "Nikola Tesla", "Innovation"),
            new("We cannot solve our problems with the same thinking we used when we created them.", "Albert Einstein", "Thinking"),
            new("Quality is not an act, it is a habit.", "Aristotle", "Excellence"),
            new("If I have seen further, it is by standing on the shoulders of giants.", "Isaac Newton", "Science"),
            new("Details make perfection, and perfection is not a detail.", "Leonardo da Vinci", "Precision"),
            new("Nothing is particularly hard if you divide it into small jobs.", "Henry Ford", "Engineering"),
            new("The way to get started is to quit talking and begin doing.", "Walt Disney", "Action"),
            new("Design is not just what it looks like and feels like. Design is how it works.", "Steve Jobs", "Design"),
            new("Simplicity is the prerequisite for reliability.", "Edsger W. Dijkstra", "Architecture"),
            new("An engineer is someone who can do for a nickel what any fool can do for a dollar.", "Arthur M. Wellington", "Efficiency"),
            new("A goal without a plan is just a wish.", "Antoine de Saint-Exupéry", "Planning"),
            new("Perfection is achieved not when there is nothing more to add, but when there is nothing left to take away.", "Antoine de Saint-Exupéry", "Simplicity"),
            new("Science is what we understand well enough to explain to a computer. Art is everything else we do.", "Donald Knuth", "Science"),
            new("Everything should be made as simple as possible, but not simpler.", "Albert Einstein", "Simplicity"),
            new("There are no secrets to success. It is the result of preparation, hard work, and learning from failure.", "Colin Powell", "Success"),
            new("The best way to predict the future is to invent it.", "Alan Kay", "Innovation"),
            new("It always seems impossible until it's done.", "Nelson Mandela", "Perseverance"),
            new("The only way to do great work is to love what you do.", "Steve Jobs", "Passion"),
            new("First, solve the problem. Then, write the code.", "John Johnson", "Problem Solving"),
            new("Genius is one percent inspiration and ninety-nine percent perspiration.", "Thomas A. Edison", "Effort"),
            new("I have not failed. I've just found 10,000 ways that won't work.", "Thomas A. Edison", "Persistence"),
            new("Measure twice, cut once.", "Craftsman Proverb", "Precision"),
            new("Form follows function.", "Louis Sullivan", "Architecture"),
            new("The details are not the details. They make the design.", "Charles Eames", "Craftsmanship"),
            new("Good engineering is simple, not complicated.", "Bjarne Stroustrup", "Engineering"),
            new("The scientist explores what is; the engineer creates what has never been.", "Theodore von Kármán", "Engineering"),
            new("Failure is simply the opportunity to begin again, this time more intelligently.", "Henry Ford", "Growth"),
            new("Action is the foundational key to all success.", "Pablo Picasso", "Action"),
            new("To invent, you need a good imagination and a pile of junk.", "Thomas A. Edison", "Creativity"),
            new("A good engineer thinks in reverse and asks: What could possibly go wrong?", "Charlie Munger", "Risk Management"),
            new("Knowing is not enough; we must apply. Willing is not enough; we must do.", "Johann Wolfgang von Goethe", "Action"),
            new("Computers are fast, accurate, and stupid. Humans are slow, inaccurate, and brilliant. Together they are powerful beyond imagination.", "Albert Einstein", "Technology"),
            new("What we need is not more information, but the right structure to understand it.", "Buckminster Fuller", "Structure"),
            new("You can't build a great building on a weak foundation.", "Gordon B. Hinckley", "Foundation"),
            new("Make it work, make it right, make it fast.", "Kent Beck", "Development"),
            new("Premature optimization is the root of all evil.", "Donald Knuth", "Optimization"),
            new("Discipline is the bridge between goals and accomplishment.", "Jim Rohn", "Discipline"),
            new("Great things are done by a series of small things brought together.", "Vincent van Gogh", "Mastery"),
            new("The most damaging phrase in the language is: 'It's always been done that way.'", "Grace Hopper", "Innovation"),
            new("A ship in port is safe, but that is not what ships are built for. Sail out and do new things.", "Grace Hopper", "Courage"),
            new("Machines should work; people should think.", "IBM Motto", "Automation"),
            new("Whatever good things we build end up building us.", "Jim Rohn", "Character"),
            new("Work expands so as to fill the time available for its completion.", "C. Northcote Parkinson", "Productivity"),
            new("The function of wisdom is to discriminate between good and evil.", "Cicero", "Wisdom"),
            new("Concentrate all your thoughts upon the work in hand. The sun's rays do not burn until brought to a focus.", "Alexander Graham Bell", "Focus"),
            new("Creativity is intelligence having fun.", "Albert Einstein", "Creativity"),
            new("Small deeds done are better than great deeds planned.", "Peter Marshall", "Action"),
            new("Do not wait; the time will never be 'just right.' Start where you stand.", "Napoleon Hill", "Initiative"),
            new("Architecture begins where engineering ends.", "Walter Gropius", "Architecture"),
            new("Less is more.", "Ludwig Mies van der Rohe", "Architecture"),
            new("God is in the details.", "Ludwig Mies van der Rohe", "Precision"),
            new("Engineering is the art of directing the great sources of power in nature for the convenience of man.", "Thomas Tredgold", "Engineering"),
            new("Always design a thing by considering it in its next larger context.", "Eliel Saarinen", "Design"),
            new("We shape our buildings; thereafter, our buildings shape us.", "Winston Churchill", "Architecture"),
            new("Success usually comes to those who are too busy to be looking for it.", "Henry David Thoreau", "Industry"),
            new("It's not that I'm so smart, it's just that I stay with problems longer.", "Albert Einstein", "Patience"),
            new("The expert in anything was once a beginner.", "Helen Hayes", "Learning"),
            new("Precision beats power, and timing beats speed.", "Conor McGregor", "Precision"),
            new("Efficiency is doing better what is already being done.", "Peter F. Drucker", "Efficiency"),
            new("Management is doing things right; leadership is doing the right things.", "Peter F. Drucker", "Leadership"),
            new("Continuous improvement is better than delayed perfection.", "Mark Twain", "Progress"),
            new("A structure is only as solid as its joints.", "Architectural Maxim", "Integrity"),
            new("If you can't explain it simply, you don't understand it well enough.", "Albert Einstein", "Clarity"),
            new("Nothing great was ever achieved without enthusiasm.", "Ralph Waldo Emerson", "Enthusiasm"),
            new("The secret of getting ahead is getting started.", "Mark Twain", "Momentum"),
            new("Simplicity is the soul of efficiency.", "Austin Freeman", "Efficiency"),
            new("We are what we repeatedly do. Excellence, then, is not an act, but a habit.", "Will Durant", "Habit"),
            new("Everything is theoretical until it is built.", "Engineering Adage", "Pragmatism"),
            new("A reliable system is an invisible system.", "Systems Architecture", "Reliability"),
            new("Data dominates. If you've chosen the right data structures, the algorithms will be self-evident.", "Rob Pike", "Architecture"),
            new("Programs must be written for people to read, and only incidentally for machines to execute.", "Harold Abelson", "Craftsmanship"),
            new("Strive for perfection in everything you do. Take the best that exists and make it better.", "Sir Henry Royce", "Excellence"),
            new("Engineering stimulates the mind. You have to get out and get your hands dirty.", "Bruce Dickinson", "Curiosity"),
            new("A person who never made a mistake never tried anything new.", "Albert Einstein", "Exploration"),
            new("The best error message is the one that never shows up.", "Thomas Fuchs", "Software"),
            new("The four most dangerous words in engineering are: 'This time it's different.'", "Sir John Templeton", "Wisdom"),
            new("Experience is simply the name we give our mistakes.", "Oscar Wilde", "Experience"),
            new("Trust, but verify.", "Engineering Rule", "Verification"),
            new("Always build with precision; the margin between success and failure is razor-thin.", "Precision Systems", "Precision"),
            new("A nickel's worth of engineering will save a dollar's worth of construction.", "Construction Maxim", "Planning"),
            new("Give me a lever long enough and a fulcrum on which to place it, and I shall move the world.", "Archimedes", "Mechanics"),
            new("The strength of the team is each individual member. The strength of each member is the team.", "Phil Jackson", "Teamwork"),
            new("There is nothing so useless as doing efficiently that which should not be done at all.", "Peter F. Drucker", "Effectiveness"),
            new("The art of structure is where to put the holes.", "Robert Le Ricolais", "Structural Engineering"),
            new("Structure without function is a corpse; function without structure is a ghost.", "Vogel", "Structural Design"),
            new("Wisdom is not a product of schooling but of the lifelong attempt to acquire it.", "Albert Einstein", "Wisdom"),
            new("In the middle of difficulty lies opportunity.", "Albert Einstein", "Resilience"),
            new("What you do today can improve all your tomorrows.", "Ralph Marston", "Future"),
            new("Excellence is never an accident. It is always the result of high intention, sincere effort, and intelligent execution.", "Aristotle", "Excellence"),
            new("The road to success and the road to failure are almost exactly the same.", "Colin R. Davis", "Perseverance"),
            new("Real integrity is doing the right thing, knowing that nobody's going to know whether you did it or not.", "Oprah Winfrey", "Integrity"),
            new("An ounce of prevention is worth a pound of cure.", "Benjamin Franklin", "Prevention"),
            new("By failing to prepare, you are preparing to fail.", "Benjamin Franklin", "Preparation"),
            new("Success is the sum of small efforts, repeated day in and day out.", "Robert Collier", "Consistency"),
            new("Great works are performed not by strength, but by perseverance.", "Samuel Johnson", "Perseverance"),
            new("It is not the strongest of the species that survives, nor the most intelligent, but the one most responsive to change.", "Charles Darwin", "Adaptability"),
            new("Opportunities multiply as they are seized.", "Sun Tzu", "Opportunity"),
            new("He who has a why to live can bear almost any how.", "Friedrich Nietzsche", "Purpose"),
            new("The future depends on what you do today.", "Mahatma Gandhi", "Impact")
        };

        public static QuoteItem GetRandomQuote()
        {
            if (Database.Count == 0)
                return new QuoteItem("Simplicity is the soul of efficiency.", "Austin Freeman", "Efficiency");

            int next;
            do
            {
                next = _rng.Next(Database.Count);
            } while (Database.Count > 1 && next == _lastIndex);

            _lastIndex = next;
            return Database[next];
        }
    }
}
