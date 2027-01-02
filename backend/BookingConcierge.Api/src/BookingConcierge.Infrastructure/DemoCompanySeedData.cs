using BookingConcierge.Domain;

namespace BookingConcierge.Infrastructure;

public static class DemoCompanySeedData
{
    private static readonly BusinessHours[] TidyHours =
    [
        new(DayOfWeek.Monday, "08:00", "17:00"),
        new(DayOfWeek.Tuesday, "08:00", "17:00"),
        new(DayOfWeek.Wednesday, "08:00", "17:00"),
        new(DayOfWeek.Thursday, "08:00", "17:00"),
        new(DayOfWeek.Friday, "08:00", "17:00"),
        new(DayOfWeek.Saturday, "08:00", "17:00"),
        new(DayOfWeek.Sunday, null, null)
    ];

    private static readonly BusinessHours[] SageHours =
    [
        new(DayOfWeek.Monday, "08:30", "17:30"),
        new(DayOfWeek.Tuesday, "08:30", "17:30"),
        new(DayOfWeek.Wednesday, "08:30", "17:30"),
        new(DayOfWeek.Thursday, "08:30", "17:30"),
        new(DayOfWeek.Friday, "08:30", "17:30"),
        new(DayOfWeek.Saturday, "09:00", "15:00"),
        new(DayOfWeek.Sunday, null, null)
    ];

    public static Company[] Create() =>
    [
        new(Guid.CreateVersion7(), "Paws & Polish Grooming", "Good grooming, happy tails.",
            "A neighborhood pet grooming studio offering bath and brush, full grooming, and nail trim services for dogs.",
            "Austin, TX", "America/Chicago", SageHours,
            [
                new("appointments", "Appointments", "Please arrive at your appointment time and let the groomer know about any health or handling needs."),
                new("coat", "Coat condition", "Severe matting may require extra care. The groomer will discuss any changes to the requested service before proceeding."),
                new("vaccination", "Vaccination", "Dogs must be current on required vaccinations. Please bring records to the appointment if requested.")
            ],
            [
                new(Guid.CreateVersion7(), "Bath & brush",
                    "A bath, blow dry, brush out, and ear cleaning for dogs.", 35, 60,
                    GroomingQuestions(35, includeCoat: true),
                    [
                        new("What is included in a bath and brush?", "The service includes a bath, blow dry, brush out, and ear cleaning."),
                        new("Can I add a nail trim?", "Nail trims are available as a separate service in this catalog.")
                    ]),
                new(Guid.CreateVersion7(), "Full groom",
                    "A bath and brush with a haircut shaped to your dog's coat and your requested style.", 60, 120,
                    GroomingQuestions(60, includeCoat: true),
                    [
                        new("Can I request a specific haircut?", "Yes. Please describe the style to the groomer at drop-off."),
                        new("How long will grooming take?", "Timing depends on your dog's size, coat, and the requested style. The listed duration is an estimate.")
                    ]),
                new(Guid.CreateVersion7(), "Nail trim",
                    "A careful nail trim for dogs.", 18, 30,
                    GroomingQuestions(18),
                    [new("Can I book only a nail trim?", "Yes. Nail trim is available as its own service.")])
            ]),
        new(Guid.CreateVersion7(), "Tidy & Co.", "A fresh home. A little more you-time.",
            "A locally operated Austin home-cleaning service offering routine and detailed residential cleaning. Estimates are based on the selected service and the customer's answers.",
            "Austin, TX", "America/Chicago", TidyHours,
            [
                new("cancellation", "Cancellation and rescheduling", "Please give at least 24 hours' notice to cancel or reschedule an appointment."),
                new("pets", "Pets", "Please secure pets before the cleaning team arrives and mention any access or safety instructions when arranging the service."),
                new("scope", "Service scope", "The selected service covers the work described for that service. Ask about any task that is not listed before booking; extra work is not automatically included.")
            ],
        [
            new(Guid.CreateVersion7(), "Standard clean",
                "Routine maintenance cleaning for lived-in homes, including common surfaces, floors, kitchens, and bathrooms.", 65, 120,
                CleaningQuestions(20, 25, deep: false),
                [
                    new("What does a standard clean include?", "It covers routine cleaning of common surfaces, floors, the kitchen, and bathrooms."),
                    new("Do I need to provide cleaning supplies?", "Standard cleaning supplies and equipment are brought by the team. Please ask in advance about a specific product or surface requirement."),
                    new("Are inside appliances included?", "Inside ovens, refrigerators, and cabinets are not included in a standard clean unless explicitly arranged in advance.")
                ]),
            new(Guid.CreateVersion7(), "Deep clean",
                "A more detailed cleaning for buildup and less frequently cleaned areas, in addition to routine cleaning tasks.", 110, 180,
                CleaningQuestions(30, 40, deep: true),
                [
                    new("How is a deep clean different?", "A deep clean adds detailed scrubbing and attention to buildup and less frequently cleaned areas."),
                    new("Does a deep clean include inside the oven or refrigerator?", "Inside appliances are not automatically included. Please confirm that task before booking."),
                    new("Is a deep clean a move-out service?", "This catalog does not list a separate move-out service. Ask the concierge about the deep clean scope before booking.")
                ])
        ]),
        new(Guid.CreateVersion7(), "Sage Home Care", "Thoughtful cleaning for everyday living.",
            "An Austin residential cleaning company focused on recurring home care and detailed cleaning visits. Estimates are illustrative and depend on the selected service and answers provided.",
            "Austin, TX", "America/Chicago", SageHours,
            [
                new("cancellation", "Cancellation and rescheduling", "Please provide at least 24 hours' notice for a cancellation or schedule change."),
                new("pets", "Pets and access", "Secure pets and make sure the agreed areas are accessible at the scheduled time."),
                new("scope", "Service scope", "Only tasks described in the selected service are included. The team should confirm any special request before the appointment.")
            ],
        [
            new(Guid.CreateVersion7(), "Standard clean",
                "Everyday residential cleaning focused on maintaining kitchens, bathrooms, floors, and reachable surfaces.", 85, 120,
                CleaningQuestions(25, 30, deep: false),
                [
                    new("What is covered in a standard clean?", "Kitchen and bathroom cleaning, floors, and reachable common surfaces are included."),
                    new("Do you bring supplies?", "The team brings standard supplies. Please check with the company before the appointment if a particular product is required."),
                    new("Can I request extra tasks?", "Special tasks should be discussed before booking; they are not automatically part of the standard clean.")
                ]),
            new(Guid.CreateVersion7(), "Deep clean",
                "A detailed residential cleaning visit that adds extra attention to buildup and hard-to-reach or infrequently cleaned areas.", 140, 180,
                CleaningQuestions(35, 45, deep: true),
                [
                    new("What extra work is part of a deep clean?", "It adds detailed scrubbing and attention to buildup and less frequently cleaned areas."),
                    new("Are inside cabinets or appliances included?", "Those areas are not automatically included. Confirm the requested task with the company before booking."),
                    new("How long does it take?", "Duration depends on the home's condition and size. This demo estimate does not calculate a guaranteed appointment duration.")
                ])
        ]),
        new(Guid.CreateVersion7(), "North Loop Mobile Auto Detail", "A clean car, wherever you are.",
            "A mobile Austin detailing service for interior refreshes, exterior care, and complete vehicle details.",
            "Austin, TX", "America/Chicago", SageHours,
            [
                new("access", "Vehicle access", "Please make the vehicle accessible at the appointment location and remove personal items before an interior service."),
                new("weather", "Weather", "Exterior services may need to be rescheduled during severe weather."),
                new("scope", "Service scope", "Heavy stains, excessive pet hair, and specialty treatments may need a separate review before work begins.")
            ],
            [
                new(Guid.CreateVersion7(), "Interior refresh",
                    "Vacuuming, wipe-down of interior surfaces, and cleaning of interior glass.", 75, 90,
                    VehicleQuestions("interior"),
                    [
                        new("Is stain removal included?", "Standard interior refresh covers routine cleaning. Heavy stain removal needs a separate review."),
                        new("Do you come to my location?", "This is a mobile service in the listed Austin service area.")
                    ]),
                new(Guid.CreateVersion7(), "Exterior wash and wax",
                    "A hand wash, exterior glass cleaning, and a protective wax finish.", 85, 90,
                    VehicleQuestions("exterior"),
                    [
                        new("Can this be done at my home?", "Yes, the service is mobile within the listed area. The vehicle needs to be accessible."),
                        new("Is paint correction included?", "Paint correction is not listed in this service. Ask the detailer before booking if you need it.")
                    ]),
                new(Guid.CreateVersion7(), "Complete detail",
                    "A detailed interior and exterior clean for a refreshed vehicle inside and out.", 145, 180,
                    VehicleQuestions("complete"),
                    [
                        new("Does a complete detail include pet hair removal?", "Excessive pet hair may need a separate review before work begins."),
                        new("How long does it take?", "The listed duration is an estimate and can vary with vehicle size and condition.")
                    ])
            ]),
        new(Guid.CreateVersion7(), "Green Thumb Yard Care", "More weekend. Less yard work.",
            "A neighborhood Austin yard-care team offering routine mowing and seasonal outdoor upkeep.",
            "Austin, TX", "America/Chicago", TidyHours,
            [
                new("access", "Yard access", "Please make sure gates are unlocked and pets are indoors during the visit."),
                new("weather", "Weather", "Outdoor visits may be moved when weather makes the work unsafe."),
                new("scope", "Service scope", "The estimate covers the selected service and details provided. Debris hauling and specialty work must be discussed separately.")
            ],
            [
                new(Guid.CreateVersion7(), "Lawn mowing and edging",
                    "A routine cut with edging along walkways and driveway borders.", 45, 60,
                    YardQuestions("mowing"),
                    [
                        new("Do you edge the driveway?", "Yes. Routine edging along walkways and driveway borders is included."),
                        new("Do I need to be home?", "You do not need to be home if the team can access the yard safely.")
                    ]),
                new(Guid.CreateVersion7(), "Seasonal yard cleanup",
                    "Leaf and light yard-debris cleanup with a tidy-up of garden beds.", 90, 120,
                    YardQuestions("cleanup"),
                    [
                        new("Is debris hauling included?", "Hauling is not automatically included. Please ask the team about disposal before booking."),
                        new("Can you work around pets?", "Please keep pets indoors while the team is working in the yard.")
                    ]),
                new(Guid.CreateVersion7(), "Shrub trimming",
                    "A shaping trim for accessible shrubs around the home.", 55, 75,
                    YardQuestions("shrubs"),
                    [
                        new("Do you remove large branches?", "Large branch removal is not listed in this service and needs a separate review."),
                        new("Can I request a specific shape?", "Please share your preferences with the team before work begins.")
                    ])
            ])
    ];

    public static Company[] CreateAdditions() => Create()
        .Where(company => company.Name is "Paws & Polish Grooming" or "North Loop Mobile Auto Detail" or "Green Thumb Yard Care")
        .ToArray();

    private static ServiceQuestion[] GroomingQuestions(decimal additionalDogRate, bool includeCoat = false) =>
    [
        new("dog-count", "How many dogs are being booked? (base price includes one)", "number", true, 1, 6, additionalDogRate, [], 1),
        new("size", "What size are the dogs?", "select", true, null, null, 0,
            [
                new("small", "Small", 0),
                new("medium", "Medium", 15),
                new("large", "Large", 30),
                new("extra-large", "Extra large", 45)
            ], 0, "dog-count"),
        .. (includeCoat ? new ServiceQuestion[]
        {
            new("coat-condition", "How would you describe the coat condition?", "select", true, null, null, 0,
                [new("maintained", "Maintained", 0), new("tangled", "Tangled", 15), new("severely-matted", "Severely matted", 25)]),
            new("nail-trim-addon", "Add a nail trim for each dog?", "select", true, null, null, 0,
                [new("no", "No", 0), new("yes", "Yes (+$18 per dog)", 18)], 0, "dog-count")
        } : [])
    ];

    private static ServiceQuestion[] CleaningQuestions(decimal bedroomRate, decimal bathroomRate, bool deep) =>
    [
        new("bedrooms", "How many bedrooms? (Studio means 0)", "number", true, 0, 6, bedroomRate, []),
        new("bathrooms", "How many bathrooms?", "number", true, 1, 6, bathroomRate, []),
        new("home-condition", "How much buildup should the team expect?", "select", true, null, null, 0,
            deep
                ? [new("light", "Light", 0), new("typical", "Typical", 15), new("heavy", "Heavy", 35)]
                : [new("light", "Light", 0), new("typical", "Typical", 0), new("heavy", "Heavy (consider a deep clean)", 35)]),
        new("pets", "Are pets regularly in the home?", "select", true, null, null, 0,
            [new("no", "No", 0), new("yes", "Yes", 10)]),
        new("inside-oven", "Add inside-oven cleaning?", "select", true, null, null, 0,
            [new("no", "No", 0), new("yes", "Yes (+$25)", 25)]),
        new("inside-refrigerator", "Add inside-refrigerator cleaning?", "select", true, null, null, 0,
            [new("no", "No", 0), new("yes", "Yes (+$30)", 30)])
    ];

    private static ServiceQuestion[] VehicleQuestions(string serviceKind) =>
    [
        new("vehicle-size", "What size is the vehicle?", "select", true, null, null, 0,
            [new("compact", "Compact", 0), new("midsize", "Midsize", 20), new("suv", "SUV", 35), new("truck", "Truck", 45)]),
        new("condition", "How would you describe the vehicle's condition?", "select", true, null, null, 0,
            [new("light", "Light dirt", 0), new("typical", "Typical use", 10), new("heavy", "Heavy soil or stains", 35)]),
        .. (serviceKind is "interior" or "complete" ? new ServiceQuestion[]
        {
            new("pet-hair", "Is there pet hair inside the vehicle?", "select", true, null, null, 0,
                [new("no", "No", 0), new("some", "Some", 15), new("heavy", "Heavy", 30)]),
            new("seat-shampoo", "Add fabric-seat shampoo?", "select", true, null, null, 0,
                [new("no", "No", 0), new("yes", "Yes (+$40)", 40)])
        } : []),
        .. (serviceKind is "exterior" or "complete" ? new ServiceQuestion[]
        {
            new("tire-dressing", "Add tire dressing?", "select", true, null, null, 0,
                [new("no", "No", 0), new("yes", "Yes (+$15)", 15)])
        } : [])
    ];

    private static ServiceQuestion[] YardQuestions(string serviceKind) =>
    [
        new("yard-size", "About how many square feet is the yard?", "number", true, 500, 20000, 0.01m, []),
        new("condition", "How would you describe the yard condition?", "select", true, null, null, 0,
            [new("routine", "Routine upkeep", 0), new("overgrown", "Overgrown", 35)]),
        .. (serviceKind == "mowing" ? new ServiceQuestion[]
        {
            new("grass-height", "How tall is the grass?", "select", true, null, null, 0,
                [new("normal", "Normal mowing height", 0), new("tall", "Tall grass", 25)]),
            new("clipping-bagging", "Should grass clippings be bagged?", "select", true, null, null, 0,
                [new("no", "No", 0), new("yes", "Yes (+$20)", 20)])
        } : serviceKind == "cleanup" ? new ServiceQuestion[]
        {
            new("leaf-volume", "How much leaf or light debris is present?", "select", true, null, null, 0,
                [new("light", "Light", 0), new("moderate", "Moderate", 25), new("heavy", "Heavy", 50)]),
            new("debris-haul-away", "Add debris haul-away?", "select", true, null, null, 0,
                [new("no", "No", 0), new("yes", "Yes (+$35)", 35)])
        } : new ServiceQuestion[]
        {
            new("shrub-count", "How many shrubs need trimming?", "number", true, 1, 30, 8, [], 1),
            new("shrub-debris-haul", "Add haul-away for the trimmed branches?", "select", true, null, null, 0,
                [new("no", "No", 0), new("yes", "Yes (+$20)", 20)])
        })
    ];
}
