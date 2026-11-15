// AI-assisted: Claude Code
namespace MarsMission
{
    /// <summary>One verified fact card for the Mission Library, window points of interest and learn cards.</summary>
    public sealed class LibraryFact
    {
        public string id;
        public string title;
        public string body;
        public string source;

        public LibraryFact(string id, string title, string body, string source)
        {
            this.id = id; this.title = title; this.body = body; this.source = source;
        }
    }

    /// <summary>
    /// The Mission Library. Every fact comes from the verified list in the build brief (section 17);
    /// nothing else is claimed. Items from the webinar's example slide are marked as such.
    /// </summary>
    public static class CampaignLibrary
    {
        private const string FactSheet = "NASA Mars Fact Sheet";
        private const string Webinar = "NASA webinar: Design and Develop Science Missions (26 March 2025)";
        private const string Slide = "Per NASA webinar slide (secondary source)";

        public static readonly LibraryFact[] Facts =
        {
            new LibraryFact("mars", "Mars at a glance",
                "Gravity is *3.71 m/s2*. Surface pressure is *6.36 mb* (4.0 to 8.7 by season). A sol lasts " +
                "24 h 39 m 35 s and a year lasts *687 days*.", FactSheet),
            new LibraryFact("earth", "Earth to Mars",
                "The distance from Earth to Mars swings between *55.7* and *401.3 million km*. " +
                "That is why launch windows matter.", FactSheet),
            new LibraryFact("moon", "Signals are not instant",
                "Radio moves at 299,792 km/s. Signal delay is distance divided by that speed: about *3.1* to " +
                "*22.3 minutes* one way to Mars.", "Our calculation from the NASA Mars Fact Sheet distances"),
            new LibraryFact("sun", "Sunlight at Mars",
                "Mars orbits at 1.52 AU, so it gets about *43%* of the sunlight Earth gets (1 / 1.52 squared). " +
                "Space weather can interfere with satellites or trigger power outages.",
                "Our calculation; NASA Science, PUNCH"),
            new LibraryFact("stars", "A long way from home",
                "At its farthest, Mars is *401.3 million km* from Earth. A message then takes about " +
                "*22.3 minutes* each way, so crews must act on their own.", "NASA Mars Fact Sheet; our calculation"),
            new LibraryFact("punch", "PUNCH: watching the solar wind",
                "Four *suitcase-sized* satellites in low Earth orbit, launched 11 March 2025. They fly near " +
                "Earth's day-night line, share a 90-degree view centred on the Sun, and use *polarised light* " +
                "to map the corona and solar wind in 3D.", "NASA Science, PUNCH"),
            new LibraryFact("phobos", "Mars Moon Sampler",
                "A New Frontiers-class *study* to find the origins of Phobos and Deimos by returning samples.", Slide),
            new LibraryFact("wind", "Wind and cold",
                "Surface winds are roughly *0 to 10 m/s*, with gusts above 100 km/h. The average temperature " +
                "is about *-81 F*. The air is thin, so the main dust hazard is *blocked sunlight*.",
                "JPL, Mars at a glance; NASA Mars poster"),
            new LibraryFact("jump", "Low gravity",
                "Jump height scales as 9.81 / 3.71, so a jump on Mars reaches about *2.6 times* higher than on Earth.",
                "Our calculation from the NASA Mars Fact Sheet"),
            new LibraryFact("jezero", "Jezero Crater",
                "Jezero Crater is at *18.4386 N, 77.5031 E*. Perseverance landed there in February 2021. NASA " +
                "weighed engineering limits, science merit and *water resource potential*.",
                "Caltech; Planetary Society; Eos"),
            new LibraryFact("segments", "Four mission segments",
                "*Launch* segment (the rocket), *Space* segment (the spacecraft), *Ground* segment (Mission " +
                "Control) and *User* segment (the scientists who use the data).", Webinar),
            new LibraryFact("process", "The six-step process",
                "Identify Need and Goals, Define Concept, Define Requirements, Design, Build and Verify, " +
                "Implement. *Begin with the end in mind.*", Webinar),
            new LibraryFact("conops", "Concept of Operations",
                "A *time-sequenced* description of how a system meets stakeholder expectations. Your debrief " +
                "report follows NASA's outline.", "NASA webinar; NASA Appendix S; SP-2016-6105 Rev 2"),
            new LibraryFact("bionutrients", "BioNutrients",
                "Foods and supplements stored for a long time, as on human missions to Mars, *lose nutrients*. " +
                "BioNutrients-2 aimed to grow yeast and produce beta carotene on the International Space Station.",
                Webinar),
            new LibraryFact("dawn", "Dawn",
                "The first spacecraft to *orbit two small bodies*: asteroid Vesta and dwarf planet Ceres.", Slide),
            new LibraryFact("sls", "SLS",
                "A *heavy-lift* launch vehicle offering reduced mission time, increased mass margins and " +
                "increased payload volume.", Slide),
            new LibraryFact("artemis", "Artemis",
                "Aims to deliver lunar surface logistics and enable *long-term* astronaut stays on the Moon.", Slide),
            new LibraryFact("compass", "COMPASS Lab",
                "NASA Glenn's COMPASS Lab conducts *rapid conceptual* spacecraft designs for NASA, industry " +
                "and the science community.", "NASA Glenn COMPASS Lab")
        };

        /// <summary>Finds a fact by id, or null.</summary>
        public static LibraryFact Find(string id)
        {
            for (int i = 0; i < Facts.Length; i++) if (Facts[i].id == id) return Facts[i];
            return null;
        }
    }
}
