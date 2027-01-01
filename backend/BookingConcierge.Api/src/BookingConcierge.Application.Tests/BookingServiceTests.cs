using BookingConcierge.Application;
using BookingConcierge.Application.Bookings;
using BookingConcierge.Application.Common;
using BookingConcierge.Application.Persistence;
using BookingConcierge.Domain;

namespace BookingConcierge.Application.Tests;

public sealed class BookingServiceTests
{
    [Fact]
    public void RequestConfirmation_RequiresEstimateAndCurrentlyAvailableSlot()
    {
        var company = CreateCompany();
        var conversation = new Conversation();
        var service = new BookingService(new TestBookingStore(company));
        Assert.Equal("estimate_required", Assert.Throws<BookingException>(() =>
            service.RequestConfirmation(company, conversation, "2027-01-01T09:00")).Code);

        conversation.Estimate = CreateEstimate(company.Services[0]);
        var unavailable = Assert.Throws<BookingException>(() =>
            service.RequestConfirmation(company, conversation, "not-a-slot"));
        Assert.Equal("slot_unavailable", unavailable.Code);
        Assert.Null(conversation.Proposal);
    }

    [Fact]
    public void RequestConfirmation_CreatesProposalForAvailableSlot()
    {
        var company = CreateCompany();
        var conversation = new Conversation { Estimate = CreateEstimate(company.Services[0]) };
        var service = new BookingService(new TestBookingStore(company));
        var slot = AppointmentScheduler.Available(company, company.Services[0], [], DateTimeOffset.UtcNow).First();

        var proposal = service.RequestConfirmation(company, conversation, slot);

        Assert.Equal(slot, proposal.Slot);
        Assert.Equal(conversation.Estimate, proposal.Estimate);
        Assert.Same(proposal, conversation.Proposal);
    }

    [Fact]
    public void RequestConfirmation_RejectsAlreadyBookedConversation()
    {
        var company = CreateCompany();
        var conversation = new Conversation
        {
            Estimate = CreateEstimate(company.Services[0]),
            Booking = new Booking(Guid.CreateVersion7(), company.Id, Guid.CreateVersion7(), "slot", CreateEstimate(company.Services[0]))
        };
        var service = new BookingService(new TestBookingStore(company));

        var exception = Assert.Throws<BookingException>(() => service.RequestConfirmation(company, conversation, "slot"));

        Assert.Equal("already_booked", exception.Code);
    }

    [Fact]
    public void Confirm_RejectsExpiredProposalAndConfirmsCurrentProposalIdempotently()
    {
        var company = CreateCompany();
        var estimate = CreateEstimate(company.Services[0]);
        var slot = AppointmentScheduler.Available(company, company.Services[0], [], DateTimeOffset.UtcNow).First();
        var proposal = new BookingProposal(Guid.CreateVersion7(), slot, estimate);
        var conversation = new Conversation { CompanyId = company.Id, Proposal = proposal };
        var store = new TestBookingStore(company, conversation);
        var service = new BookingService(store);

        Assert.Equal("proposal_expired", Assert.Throws<BookingException>(() =>
            service.Confirm(company.Id, conversation.Id, Guid.CreateVersion7())).Code);

        var confirmed = service.Confirm(company.Id, conversation.Id, proposal.Id);
        Assert.NotNull(confirmed.Booking);
        Assert.Equal(slot, confirmed.Booking!.Slot);
        Assert.Same(confirmed, service.Confirm(company.Id, conversation.Id, proposal.Id));
        Assert.Single(store.Confirmed);
    }

    private static Company CreateCompany() => new(Guid.CreateVersion7(), "Company", "", "", "", "UTC",
        Enum.GetValues<DayOfWeek>().Select(day => new BusinessHours(day, "00:00", "23:59")).ToArray(), [],
        [new Service(Guid.CreateVersion7(), "Service", "", 100m, 60, [], [])]);

    private static Estimate CreateEstimate(Service service) => new(service.Id, service.Name, new(), [new("Base service", 100m)], 100m);

    private sealed class TestBookingStore(Company company, Conversation? conversation = null) : IBookingStore
    {
        public List<Booking> Confirmed { get; } = [];
        public Company[] GetCompanies() => [company];
        public Company GetCompany(Guid companyId) => companyId == company.Id ? company : throw new BookingException("Company not found.", "company_not_found", 404);
        public Conversation Load(Guid companyId, Guid conversationId) => conversation ?? throw new BookingException("Conversation not found.", "conversation_not_found", 404);
        public void Save(Conversation item) { }
        public Booking[] GetBookings(Guid companyId) => Confirmed.Where(item => item.CompanyId == companyId).ToArray();
        public bool Confirm(Booking booking, Conversation item) { Confirmed.Add(booking); return true; }
    }
}
