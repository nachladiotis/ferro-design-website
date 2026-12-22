using System.Text.RegularExpressions;

namespace FerroDesign.Web.Catalog;

/// <summary>Sample catalog used until the PostgreSQL database is added.</summary>
public sealed partial class InMemoryCatalog : ICatalog
{
    private readonly List<Category> _categories;
    private readonly List<Product> _products;

    public InMemoryCatalog()
    {
        _categories =
        [
            new("tables", T("Τραπέζια", "Tables"),
                T("Τραπέζια φαγητού, σαλονιού, βοηθητικά και γραφεία, σε συγκολλημένους μεταλλικούς σκελετούς με επιφάνεια από μασίφ ξύλο, πέτρα ή γυαλί.",
                  "Dining, coffee and side tables and desks, built on welded steel frames with solid wood, stone or glass tops."),
                T("Τραπέζι από καρυδιά σε φωτεινό χώρο", "Walnut dining table in a bright room"),
                [T("Φαγητού", "Dining"), T("Σαλονιού", "Coffee"), T("Βοηθητικά", "Side"), T("Γραφεία", "Desks")]),
            new("chairs-and-stools", T("Καρέκλες και σκαμπό", "Chairs and stools"),
                T("Καρέκλες και σκαμπό με μεταλλικό σκελετό και κάθισμα από μασίφ δρυ ή καρυδιά.",
                  "Chairs and stools with steel frames and solid oak or walnut seats."),
                T("Σκαμπό μπαρ σε πάγκο κουζίνας", "Bar stools at a kitchen counter"),
                [T("Καρέκλες φαγητού", "Dining chairs"), T("Σκαμπό μπαρ", "Bar stools"), T("Πολυθρόνες", "Lounge")]),
            new("benches", T("Πάγκοι", "Benches"),
                T("Πάγκοι για το χολ, το τραπέζι φαγητού και τον κήπο.",
                  "Benches for the hall, the dining table and the garden."),
                T("Δρύινος πάγκος σε είσοδο", "Oak bench in an entrance hall"),
                [T("Εσωτερικού χώρου", "Indoor"), T("Εξωτερικού χώρου", "Outdoor")]),
            new("shelving-and-wall-systems", T("Ράφια και συστήματα τοίχου", "Shelving and wall systems"),
                T("Ελεύθερα ράφια και συστήματα τοίχου, φτιαγμένα στα μέτρα του τοίχου σας.",
                  "Freestanding shelves and wall systems, made to fit your wall."),
                T("Ράφι από ατσάλι και δρυ σε λευκό τοίχο", "Steel and oak shelving on a white wall"),
                [T("Ελεύθερα", "Freestanding"), T("Επιτοίχια", "Wall-mounted"), T("Κουζίνα", "Kitchen")]),
            new("furniture-bases-and-legs", T("Βάσεις και πόδια επίπλων", "Furniture bases and legs"),
                T("Μεταλλικές βάσεις και πόδια για τις δικές σας επιφάνειες. Σε όποιο ύψος και φινίρισμα θέλετε.",
                  "Steel bases and legs for your own tops. Any height, any finish."),
                T("Μαύρη βάση Χ κάτω από πέτρινη επιφάνεια", "Black X-base under a stone top"),
                [T("Βάσεις τραπεζιού", "Table bases"), T("Πόδια", "Legs"), T("Κολόνες", "Pedestals")]),
            new("mirrors-and-decor", T("Καθρέφτες και διακόσμηση", "Mirrors and decor"),
                T("Καθρέφτες, κρεμάστρες και μικρά κομμάτια από ατσάλι και μπρούντζο.",
                  "Mirrors, hooks and small pieces in steel and bronze."),
                T("Καθρέφτης με καμάρα και μαύρο μεταλλικό πλαίσιο", "Arch mirror with a black steel frame"),
                [T("Καθρέφτες", "Mirrors"), T("Διακόσμηση", "Decor")]),
            new("custom-builds", T("Κατασκευές κατά παραγγελία", "Custom builds"),
                T("Κομμάτια που έχουμε φτιάξει κατά παραγγελία. Πείτε μας τι χρειάζεστε και θα το σχεδιάσουμε και θα σας δώσουμε τιμή.",
                  "Pieces we have made to order. Tell us what you need and we will draw and quote it."),
                T("Εστιατόριο με τραπέζια κατά παραγγελία", "Restaurant interior with custom tables"),
                [T("Σπίτια", "Homes"), T("Εστιατόρια", "Restaurants"), T("Γραφεία", "Offices")]),
        ];

        _products = Seed();
    }

    public IReadOnlyList<Category> Categories => _categories;

    public Category? FindCategory(string slug) =>
        _categories.FirstOrDefault(c => c.Slug.Equals(slug, StringComparison.OrdinalIgnoreCase));

    public Product? FindProduct(string slug) =>
        _products.FirstOrDefault(p => p.Slug.Equals(slug, StringComparison.OrdinalIgnoreCase));

    public int CountProducts(string categorySlug) => _products.Count(p => p.CategorySlug == categorySlug);

    public IReadOnlyList<Product> ProductsIn(string categorySlug, string? subcategory, ProductSort sort)
    {
        var query = _products.Where(p => p.CategorySlug == categorySlug);
        if (!string.IsNullOrEmpty(subcategory))
        {
            query = query.Where(p => p.Subcategory.Equals(subcategory, StringComparison.OrdinalIgnoreCase));
        }

        query = sort switch
        {
            ProductSort.Newest => query.OrderByDescending(p => p.AddedOn),
            ProductSort.PriceAscending => query.OrderBy(p => p.Price),
            ProductSort.PriceDescending => query.OrderByDescending(p => p.Price),
            _ => query.OrderBy(p => p.Popularity),
        };
        return query.ToList();
    }

    public IReadOnlyList<Product> Featured() =>
        new[] { "FD-S051", "FD-C110", "FD-C100", "FD-S050" }
            .Select(code => _products.First(p => p.Code == code))
            .ToList();

    public IReadOnlyList<Product> Related(Product product, int count) =>
        _products.Where(p => p.CategorySlug == product.CategorySlug && p.Slug != product.Slug)
            .OrderBy(p => p.Popularity)
            .Take(count)
            .ToList();

    private static Text T(string el, string en) => new(el, en);

    private static List<Product> Seed()
    {
        var list = new List<Product>();
        var day = new DateOnly(2026, 1, 5);

        void Add(string category, string sub, string code, Text name, Text summary, decimal price,
            decimal? priceMax = null, Text? description = null, IReadOnlyList<OptionGroup>? options = null,
            IReadOnlyList<Specification>? specs = null, int photos = 0)
        {
            list.Add(new Product
            {
                Slug = Slugify(name.En),
                Code = code,
                Name = name,
                CategorySlug = category,
                Subcategory = Slugify(sub),
                Summary = summary,
                Price = price,
                PriceMax = priceMax,
                Description = description,
                Options = options ?? [],
                Specifications = specs ?? [new(T("Υλικά", "Materials"), summary)],
                Photos = Enumerable.Range(1, photos)
                    .Select(n => new Photo($"~/images/products/{code.ToLowerInvariant()}/{n}"))
                    .ToList(),
                Popularity = list.Count,
                AddedOn = day.AddDays(list.Count * 9 % 97),
            });
        }

        OptionGroup Tops(string selected = "oak") => new(T("Επιφάνεια", "Top"),
        [
            new(T("Δρυς", "Oak"), "#B88C61"), new(T("Καρυδιά", "Walnut"), "#5C3D29"),
            new(T("Μάρμαρο", "Marble"), "#E6E3DC"), new(T("Γυαλί", "Glass"), "#D1E0E0"),
        ], selected);
        OptionGroup Finish(string selected = "matte-black") => new(T("Φινίρισμα βάσης", "Base finish"),
        [
            new(T("Ματ μαύρο", "Matte black"), "#141414"), new(T("Ακατέργαστο ατσάλι", "Raw steel"), "#737578"),
            new(T("Μπρούντζος", "Bronze"), "#8C6B40"),
        ], selected);
        OptionGroup Sizes(string selected, params string[] sizes) =>
            new(T("Μέγεθος", "Size"), sizes.Select(s => new OptionChoice(T(s, s))).ToList(), Slugify(selected));

        // Workshop pieces with real photos. Prices are placeholders until the workshop sets them.
        const string tables = "tables";
        Add(tables, "Side", "FD-S051", T("Βοηθητικό τραπέζι Z", "Z Side Table"),
            T("Επιφάνεια σε απόχρωση δρυός, ματ μαύρο ατσάλι", "Oak-look top, matte black steel"), 210, photos: 3);
        Add(tables, "Coffee", "FD-C110", T("Τραπέζι σαλονιού Wrap", "Wrap Coffee Table"),
            T("Επιφάνεια σε απόχρωση δρυός, ατσάλινα πλαίσια που αγκαλιάζουν τις άκρες", "Oak-look top, steel frames wrapping the ends"), 390, photos: 2);
        Add(tables, "Coffee", "FD-C100", T("Μεταλλικό τραπέζι σαλονιού με καμπύλο ράφι", "Steel Coffee Table with Curved Shelf"),
            T("Όλο από ματ μαύρο ατσάλι, καμπύλο ράφι από κάτω", "All matte black steel, curved shelf below"), 450, photos: 3);
        Add(tables, "Side", "FD-S050", T("Βοηθητικό τραπέζι με πόδια Π", "U-Leg Side Table"),
            T("Επιφάνεια σε απόχρωση καρυδιάς, ματ μαύρο ατσάλι", "Walnut-look top, matte black steel"), 190, photos: 2);
        Add(tables, "Dining", "FD-T180", T("Τραπέζι φαγητού Ferro 180", "Ferro Dining Table 180"),
            T("180 × 90 cm, επιφάνεια δρυς, ματ μαύρο ατσάλι", "180 × 90 cm, oak top, matte black steel"), 1290, 1890,
            T("Το Ferro είναι το καθημερινό μας τραπέζι φαγητού: μασίφ επιφάνεια πάνω σε σκελετό που συγκολλάμε από ατσάλινο κοιλοδοκό 60 mm. "
              + "Η επιφάνεια είναι λαδωμένη, όχι βερνικωμένη, οπότε τα σημάδια τρίβονται και ξαναλαδώνονται στο σπίτι. "
              + "Διαλέξτε δρυ ή καρυδιά για ζεστασιά, μάρμαρο για μια δροσερή, βαριά επιφάνεια ή γυαλί για να φαίνεται ο σκελετός.",
              "The Ferro is our everyday dining table: a solid top on a frame we weld from 60 mm steel tube. "
              + "The top is oiled, not lacquered, so marks can be sanded out and re-oiled at home. "
              + "Choose oak or walnut for warmth, marble for a cool heavy top, or glass to show the frame."),
            [Tops(), Finish(), Sizes("180 × 90 cm", "160 × 90 cm", "180 × 90 cm", "220 × 100 cm")],
            [
                new(T("Διαστάσεις", "Dimensions"), T("180 × 90 × 75 cm (Μ × Π × Υ)", "180 × 90 × 75 cm (L × W × H)")),
                new(T("Επιφάνεια", "Top"), T("Μασίφ δρυς, 40 mm, λάδι-κερί", "Solid oak, 40 mm, hard-wax oil")),
                new(T("Σκελετός", "Frame"), T("Ατσάλινος κοιλοδοκός 60 × 60 mm, συγκολλημένος, ηλεκτροστατική βαφή", "60 × 60 mm steel tube, welded, powder-coated")),
                new(T("Βάρος", "Weight"), T("58 kg", "58 kg")),
                new(T("Θέσεις", "Seats"), T("6–8 άτομα", "6–8 people")),
                new(T("Συναρμολόγηση", "Assembly"), T("Τα πόδια βιδώνουν στον σκελετό. Περιλαμβάνονται τα εργαλεία.", "Legs bolt to the frame. Tools included.")),
            ]);
        Add(tables, "Dining", "FD-T220", T("Τραπέζι φαγητού Ferro 220", "Ferro Dining Table 220"),
            T("220 × 100 cm, επιφάνεια καρυδιάς, ματ μαύρο ατσάλι", "220 × 100 cm, walnut top, matte black steel"), 1590, 2190,
            T("Η μεγάλη εκδοχή του Ferro, για οκτώ έως δέκα άτομα.", "The long version of the Ferro, for eight to ten people."),
            [Tops("walnut"), Finish(), Sizes("220 × 100 cm", "200 × 100 cm", "220 × 100 cm", "240 × 100 cm")]);
        Add(tables, "Dining", "FD-T120R", T("Στρογγυλό τραπέζι με κολόνα", "Round Pedestal Table"),
            T("Ø 120 cm, γυάλινη επιφάνεια, ματ μαύρο ατσάλι", "Ø 120 cm, glass top, matte black steel"), 980);
        Add(tables, "Coffee", "FD-C090", T("Τραπέζι σαλονιού Hairpin", "Hairpin Coffee Table"),
            T("Ø 90 cm, καπνιστή δρυς, πόδια από ακατέργαστο ατσάλι", "Ø 90 cm, smoked oak, raw steel legs"), 420);
        Add(tables, "Coffee", "FD-C120", T("Τραπέζι σαλονιού Slab 120", "Slab Coffee Table 120"),
            T("120 × 60 cm, μαρμάρινη επιφάνεια, μπρούντζινη βάση", "120 × 60 cm, marble top, bronze base"), 890, 1190,
            options: [Tops("marble"), Finish("bronze")]);
        Add(tables, "Side", "FD-S045", T("Βοηθητικό τραπέζι Loop", "Loop Side Table"),
            T("Ø 45 × 55 cm, δρυς, ματ μαύρο ατσάλι", "Ø 45 × 55 cm, oak, matte black steel"), 260);
        Add(tables, "Side", "FD-S040", T("Βοηθητικό τραπέζι Pin", "Pin Side Table"),
            T("40 × 40 × 60 cm, ακατέργαστο ατσάλι", "40 × 40 × 60 cm, raw steel"), 190);
        Add(tables, "Desks", "FD-D140", T("Γραφείο Workshop 140", "Workshop Desk 140"),
            T("140 × 70 cm, επιφάνεια δρυς, ματ μαύρο ατσάλι", "140 × 70 cm, oak top, matte black steel"), 780);
        Add(tables, "Desks", "FD-D160", T("Γραφείο Frame 160", "Frame Desk 160"),
            T("160 × 75 cm, επιφάνεια καρυδιάς, δύο συρτάρια", "160 × 75 cm, walnut top, two drawers"), 1150, 1450,
            options: [Tops("walnut"), Finish()]);

        const string chairs = "chairs-and-stools";
        Add(chairs, "Dining chairs", "FD-CH01", T("Καρέκλα φαγητού Frame", "Frame Dining Chair"),
            T("Κάθισμα και πλάτη από δρυ, ματ μαύρο ατσάλι", "Oak seat and back, matte black steel"), 240);
        Add(chairs, "Dining chairs", "FD-CH03", T("Καρέκλα Bistro", "Bistro Chair"),
            T("Ματ μαύρο ατσάλι, κάθισμα από δρυ", "Matte black steel, oak seat"), 180);
        Add(chairs, "Lounge", "FD-CH02", T("Πολυθρόνα Wire", "Wire Lounge Chair"),
            T("Μεταλλικός σκελετός, μάλλινο μαξιλάρι", "Steel frame, wool cushion"), 480, 620);
        Add(chairs, "Bar stools", "FD-ST75", T("Σκαμπό μπαρ Loft", "Loft Bar Stool"),
            T("Ύψος καθίσματος 75 cm, κάθισμα από δρυ", "Seat height 75 cm, oak seat"), 210);
        Add(chairs, "Bar stools", "FD-ST65", T("Σκαμπό πάγκου Loft", "Loft Counter Stool"),
            T("Ύψος καθίσματος 65 cm, κάθισμα από δρυ", "Seat height 65 cm, oak seat"), 195);
        Add(chairs, "Bar stools", "FD-ST45", T("Χαμηλό σκαμπό 45", "Low Stool 45"),
            T("45 cm, κάθισμα καρυδιάς, ακατέργαστο ατσάλι", "45 cm, walnut seat, raw steel"), 120);

        const string benches = "benches";
        Add(benches, "Indoor", "FD-B140", T("Πάγκος από δρυ και ατσάλι", "Oak & Steel Bench"),
            T("140 × 35 × 45 cm, λαδωμένη δρυς", "140 × 35 × 45 cm, oiled oak"), 390);
        Add(benches, "Indoor", "FD-B180", T("Πάγκος από δρυ και ατσάλι 180", "Oak & Steel Bench 180"),
            T("180 × 35 × 45 cm, λαδωμένη δρυς", "180 × 35 × 45 cm, oiled oak"), 450);
        Add(benches, "Indoor", "FD-B120", T("Πάγκος εισόδου με ράφι", "Entryway Bench with Shelf"),
            T("120 × 38 cm, δρυς και ατσάλι", "120 × 38 cm, oak and steel"), 340);
        Add(benches, "Indoor", "FD-B200", T("Πάγκος από φέτα καρυδιάς", "Live-edge Walnut Bench"),
            T("200 × 40 cm, φέτα καρυδιάς με φυσικό τελείωμα", "200 × 40 cm, walnut slab"), 720, 980);
        Add(benches, "Indoor", "FD-B100", T("Πάγκος με τάβλες 100", "Slat Bench 100"),
            T("100 × 35 cm, τάβλες δρυς", "100 × 35 cm, oak slats"), 280);
        Add(benches, "Outdoor", "FD-B160", T("Πάγκος κήπου 160", "Garden Bench 160"),
            T("Μεταλλικός σκελετός, τάβλες iroko", "Steel frame, iroko slats"), 520);

        const string shelving = "shelving-and-wall-systems";
        Add(shelving, "Freestanding", "FD-SH5", T("Ράφι σκάλα 5", "Ladder Shelf 5"),
            T("80 × 35 × 190 cm, ράφια δρυς", "80 × 35 × 190 cm, oak boards"), 560);
        Add(shelving, "Wall-mounted", "FD-SH3", T("Επιτοίχιο ράφι με ράγα", "Wall Rail Shelf"),
            T("120 cm, ράφια δρυς, 3 επίπεδα", "120 cm, oak boards, 3 tiers"), 320);
        Add(shelving, "Freestanding", "FD-SHB", T("Βιβλιοθήκη Grid", "Bookcase Grid"),
            T("160 × 35 × 200 cm", "160 × 35 × 200 cm"), 1240, 1600);
        Add(shelving, "Wall-mounted", "FD-SHW", T("Επιτοίχιο ράφι με κρυφό στήριγμα", "Floating Wall Shelf"),
            T("90 × 22 cm, δρυς, κρυφό στήριγμα", "90 × 22 cm, oak, hidden bracket"), 95);
        Add(shelving, "Kitchen", "FD-SHK", T("Σύστημα ράγας κουζίνας", "Kitchen Rail System"),
            T("Μήκος στα μέτρα σας, ατσάλι και δρυς", "Custom length, steel and oak"), 380, 900);
        Add(shelving, "Freestanding", "FD-SHC", T("Γωνιακή ραφιέρα", "Corner Shelf Unit"),
            T("60 × 60 × 180 cm", "60 × 60 × 180 cm"), 450);

        const string bases = "furniture-bases-and-legs";
        Add(bases, "Table bases", "FD-LZ", T("Βάση Z για βοηθητικό τραπέζι", "Z Side Table Base"),
            T("Ματ μαύρο ατσάλι, χωρίς επιφάνεια", "Matte black steel, top not included"), 120, photos: 2);
        Add(bases, "Table bases", "FD-LCB", T("Βάση C για βοηθητικό τραπέζι", "C Side Table Base"),
            T("Ματ μαύρο ατσάλι, γλιστράει κάτω από τον καναπέ", "Matte black steel, slides under the sofa"), 130, photos: 1);
        Add(bases, "Table bases", "FD-LS", T("Βάση με κάθετες λάμες", "Slatted Cube Base"),
            T("Ματ μαύρο ατσάλι, κάθετες λάμες στη μία πλευρά", "Matte black steel, vertical slats on one side"), 160, photos: 3);
        Add(bases, "Legs", "FD-L71", T("Πόδια Hairpin 71, σετ 4", "Hairpin Legs 71, set of 4"),
            T("71 cm, ακατέργαστο ατσάλι", "71 cm, raw steel"), 90);
        Add(bases, "Table bases", "FD-LU", T("Πόδια τραπεζιού σε σχήμα Π, ζεύγος", "U-Frame Table Legs, pair"),
            T("72 × 80 cm, ματ μαύρο", "72 × 80 cm, matte black"), 210);
        Add(bases, "Table bases", "FD-LX", T("Βάση Χ για τραπέζια φαγητού", "X-Base for Dining Tables"),
            T("72 × 160 cm, ματ μαύρο", "72 × 160 cm, matte black"), 340);
        Add(bases, "Table bases", "FD-LT", T("Τραπεζοειδή πόδια, ζεύγος", "Trapezoid Legs, pair"),
            T("72 × 70 cm, ακατέργαστο ατσάλι", "72 × 70 cm, raw steel"), 230);
        Add(bases, "Pedestals", "FD-LP", T("Στρογγυλή βάση κολόνα", "Round Pedestal Base"),
            T("Ø 50 cm, για επιφάνειες έως Ø 120 cm", "Ø 50 cm, for tops up to Ø 120 cm"), 280);
        Add(bases, "Legs", "FD-LC", T("Πόδια τραπεζιού σαλονιού, σετ 4", "Coffee Table Legs, set of 4"),
            T("40 cm, μπρούντζινο φινίρισμα", "40 cm, bronze finish"), 110);

        const string mirrors = "mirrors-and-decor";
        Add(mirrors, "Mirrors", "FD-M60", T("Καθρέφτης με καμάρα 60", "Arch Mirror 60"),
            T("60 × 160 cm, μαύρο μεταλλικό πλαίσιο", "60 × 160 cm, black steel frame"), 320);
        Add(mirrors, "Mirrors", "FD-MR80", T("Στρογγυλός καθρέφτης 80", "Round Mirror 80"),
            T("Ø 80 cm, μπρούντζινο πλαίσιο", "Ø 80 cm, bronze frame"), 260);
        Add(mirrors, "Decor", "FD-DH5", T("Κρεμάστρα τοίχου", "Wall Hook Rail"),
            T("60 cm, 5 γάντζοι, δρυς και ατσάλι", "60 cm, 5 hooks, oak and steel"), 95);
        Add(mirrors, "Decor", "FD-DC3", T("Σετ κηροπήγια", "Candle Holder Set"),
            T("Ατσάλι, 3 ύψη", "Steel, 3 heights"), 90);
        Add(mirrors, "Decor", "FD-DP70", T("Βάση για φυτά", "Plant Stand"),
            T("30 × 30 × 70 cm, ματ μαύρο", "30 × 30 × 70 cm, matte black"), 110);
        Add(mirrors, "Decor", "FD-DCS", T("Καλόγερος", "Coat Stand"),
            T("175 cm, ατσάλι και δρυς", "175 cm, steel and oak"), 180);

        const string custom = "custom-builds";
        Add(custom, "Restaurants", "FD-CU01", T("Τραπέζι εστιατορίου, ανά τεμάχιο", "Restaurant Table, per table"),
            T("Επιφάνεια δρυς, μεταλλική βάση, σε κάθε μέγεθος", "Oak top, steel base, any size"), 690, 1200);
        Add(custom, "Homes", "FD-CU02", T("Βιβλιοθήκη τοίχου", "Library Wall"),
            T("Μεταλλικά ράφια από το πάτωμα ως το ταβάνι", "Floor-to-ceiling steel shelving"), 1600, 6000);
        Add(custom, "Offices", "FD-CU03", T("Γραφείο υποδοχής", "Reception Desk"),
            T("Μεταλλικός σκελετός, πρόσοψη από δρυ", "Steel frame, oak front"), 1450, 4000);
        Add(custom, "Homes", "FD-CU04", T("Βάση νησίδας κουζίνας", "Kitchen Island Base"),
            T("Μεταλλικός σκελετός για πέτρινες επιφάνειες", "Steel frame for stone tops"), 980, 2500);
        Add(custom, "Restaurants", "FD-CU05", T("Πάγκος μπαρ", "Bar Counter"),
            T("Ατσάλι και καρυδιά", "Steel and walnut"), 1200, 5000);
        Add(custom, "Homes", "FD-CU06", T("Σκελετός κρεβατιού", "Bed Frame"),
            T("Ατσάλι και δρυς, σε κάθε μέγεθος", "Steel and oak, any size"), 1100, 2200);

        return list;
    }

    public static string Slugify(string text) => NonSlug().Replace(text.ToLowerInvariant(), "-").Trim('-');

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonSlug();
}
