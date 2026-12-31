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
                CleaningQuestions(20, 25),
                [
                    new("What does a standard clean include?", "It covers routine cleaning of common surfaces, floors, the kitchen, and bathrooms."),
                    new("Do I need to provide cleaning supplies?", "Standard cleaning supplies and equipment are brought by the team. Please ask in advance about a specific product or surface requirement."),
                    new("Are inside appliances included?", "Inside ovens, refrigerators, and cabinets are not included in a standard clean unless explicitly arranged in advance.")
                ]),
            new(Guid.CreateVersion7(), "Deep clean",
                "A more detailed cleaning for buildup and less frequently cleaned areas, in addition to routine cleaning tasks.", 110, 180,
                CleaningQuestions(30, 40),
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
                CleaningQuestions(25, 30),
                [
                    new("What is covered in a standard clean?", "Kitchen and bathroom cleaning, floors, and reachable common surfaces are included."),
                    new("Do you bring supplies?", "The team brings standard supplies. Please check with the company before the appointment if a particular product is required."),
                    new("Can I request extra tasks?", "Special tasks should be discussed before booking; they are not automatically part of the standard clean.")
                ]),
            new(Guid.CreateVersion7(), "Deep clean",
                "A detailed residential cleaning visit that adds extra attention to buildup and hard-to-reach or infrequently cleaned areas.", 140, 180,
                CleaningQuestions(35, 45),
                [
                    new("What extra work is part of a deep clean?", "It adds detailed scrubbing and attention to buildup and less frequently cleaned areas."),
                    new("Are inside cabinets or appliances included?", "Those areas are not automatically included. Confirm the requested task with the company before booking."),
                    new("How long does it take?", "Duration depends on the home's condition and size. This demo estimate does not calculate a guaranteed appointment duration.")
                ])
        ])
    ];

    private static ServiceQuestion[] CleaningQuestions(decimal bedroomRate, decimal bathroomRate) =>
    [
        new("bedrooms", "How many bedrooms? (Studio means 0)", "number", true, 0, 6, bedroomRate, []),
        new("bathrooms", "How many bathrooms?", "number", true, 1, 6, bathroomRate, [])
    ];
}
