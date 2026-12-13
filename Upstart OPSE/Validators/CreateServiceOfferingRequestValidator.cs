using FluentValidation;
using Upstart.Constants;
using Upstart.Models.Platform;

namespace Upstart.Validators
{
    public class CreateServiceOfferingRequestValidator : AbstractValidator<CreateServiceOfferingRequest>
    {
        public CreateServiceOfferingRequestValidator()
        {
            RuleFor(x => x.Title)
                .NotEmpty().WithMessage("A service title is required.")
                .MaximumLength(200);

            // Drafts bypass strict field completion — only title is required.
            When(x => !x.SavedAsDraft, () =>
            {
                RuleFor(x => x.Description)
                    .NotEmpty().WithMessage("Description is required to publish.")
                    .MaximumLength(4000);

                RuleFor(x => x.Category)
                    .NotEmpty().WithMessage("Category is required to publish.")
                    .MaximumLength(100);

                RuleFor(x => x.BasePrice)
                    .GreaterThanOrEqualTo(0).WithMessage("Base price cannot be negative.");

                RuleFor(x => x.PricingTiers)
                    .NotNull().WithMessage("Published services require pricing tiers.")
                    .Must(t => t != null && t.Count >= 2 && t.Count <= 4)
                    .WithMessage("Published services must have between 2 and 4 service tiers.");

                RuleForEach(x => x.PricingTiers!).ChildRules(tier =>
                {
                    tier.RuleFor(t => t.TierName).NotEmpty().MaximumLength(100);
                    tier.RuleFor(t => t.Price).GreaterThanOrEqualTo(0);
                    tier.RuleFor(t => t.DeliveryDays).GreaterThanOrEqualTo(0);
                });
            });

            When(x => x.SavedAsDraft && x.PricingTiers != null, () =>
            {
                RuleFor(x => x.PricingTiers!)
                    .Must(t => t.Count <= 4)
                    .WithMessage("A service can have at most 4 tiers.");
            });
        }
    }

    public class CancelOrderRequestValidator : AbstractValidator<CancelOrderRequest>
    {
        public CancelOrderRequestValidator()
        {
            RuleFor(x => x.Reason)
                .NotEmpty().WithMessage("A cancellation reason is required.")
                .MinimumLength(5).WithMessage("Please provide a more detailed cancellation reason.")
                .MaximumLength(2000);
        }
    }

    public class CreateOrderRequestValidator : AbstractValidator<CreateOrderRequest>
    {
        public CreateOrderRequestValidator()
        {
            RuleFor(x => x.ProviderUserId)
                .NotEmpty()
                .When(x => x.ProductId is null or <= 0)
                .WithMessage("ProviderUserId is required unless ProductId is provided.");
            RuleFor(x => x.ListingTitle).NotEmpty().MaximumLength(200);
            RuleFor(x => x.UnitPrice).GreaterThanOrEqualTo(0);
            RuleFor(x => x.Quantity).GreaterThan(0);
            RuleFor(x => x.PaymentMethod)
                .Must(PaymentMethods.IsAllowed)
                .WithMessage("Payment method must be COD, IBFT, Stripe, or ManualProof.");
        }
    }

    public class YutaChatRequestValidator : AbstractValidator<YutaChatRequest>
    {
        public YutaChatRequestValidator()
        {
            RuleFor(x => x.Message)
                .NotEmpty().WithMessage("Message is required.")
                .MaximumLength(Upstart.Services.Platform.Yuta.YutaPolicy.MaxInputChars);
            RuleFor(x => x.History)
                .Must(h => h == null || h.Count <= 20)
                .WithMessage("History is too long.");
        }
    }

    public class CreateMarketplaceItemRequestValidator : AbstractValidator<CreateMarketplaceItemRequest>
    {
        public CreateMarketplaceItemRequestValidator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
            RuleFor(x => x.Price).GreaterThanOrEqualTo(0);
            RuleFor(x => x.WholesalePrice)
                .GreaterThanOrEqualTo(0)
                .When(x => x.WholesalePrice.HasValue);
            RuleFor(x => x.WholesalePrice)
                .LessThanOrEqualTo(x => x.Price)
                .When(x => x.WholesalePrice.HasValue)
                .WithMessage("Wholesale price cannot exceed the retail price.");
            RuleFor(x => x.InitialQuantity).GreaterThan(0);
            RuleFor(x => x.CurrentQuantity).GreaterThanOrEqualTo(0);
        }
    }

    public class UpdateMarketplaceItemRequestValidator : AbstractValidator<UpdateMarketplaceItemRequest>
    {
        public UpdateMarketplaceItemRequestValidator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
            RuleFor(x => x.Price).GreaterThanOrEqualTo(0);
            RuleFor(x => x.WholesalePrice)
                .GreaterThanOrEqualTo(0)
                .When(x => x.WholesalePrice.HasValue);
            RuleFor(x => x.WholesalePrice)
                .LessThanOrEqualTo(x => x.Price)
                .When(x => x.WholesalePrice.HasValue)
                .WithMessage("Wholesale price cannot exceed the retail price.");
        }
    }
}
