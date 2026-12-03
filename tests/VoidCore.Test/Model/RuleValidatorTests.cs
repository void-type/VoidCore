using VoidCore.Model.Functional;
using VoidCore.Model.RuleValidator;
using VoidCore.Model.Text;
using Xunit;

namespace VoidCore.Test.Model;

public class RuleValidatorTests
{
    [Theory]
    [InlineData(false, false, false, true, false)]
    [InlineData(false, false, true, false, false)]
    [InlineData(false, false, true, true, false)]
    [InlineData(false, true, false, false, true)]
    [InlineData(false, true, false, true, false)]
    [InlineData(false, true, true, false, false)]
    [InlineData(false, true, true, true, false)]
    [InlineData(true, false, false, false, true)]
    [InlineData(true, false, false, true, false)]
    [InlineData(true, false, true, false, false)]
    [InlineData(true, false, true, true, false)]
    [InlineData(true, true, false, false, true)]
    [InlineData(true, true, false, true, false)]
    [InlineData(true, true, true, true, false)]
    public void Validation_satisfies_truth_table(bool isInvalid1, bool isInValid2, bool isSuppressed1, bool isSuppressed2, bool failureExpected)
    {
        var result = new TruthTableValidator().Validate(new TruthTableParams(isInvalid1, isInValid2, isSuppressed1, isSuppressed2));

        Assert.NotEqual(failureExpected, result.IsSuccess);
        Assert.Equal(failureExpected, result.IsFailed);
        Assert.Equal(failureExpected, result.Failures.Any());
    }

    [Fact]
    public void Failures_can_be_constructed_from_the_entity_properties()
    {
        var result = new FailureBuilderValidator().Validate(new Entity("invalid"));

        Assert.Single(result.Failures);

        var failure = result.Failures.Single();

        Assert.Equal("invalid", failure.Message);
        Assert.Equal("StringProperty", failure.UiHandle);
    }

    [Fact]
    public void Derived_classes_can_be_validated()
    {
        var result = new FailureBuilderValidator().Validate(new DerivedEntity("invalid"));

        Assert.True(result.IsFailed);
        Assert.True(result.Failures.Any());

        result = new FailureBuilderValidator().Validate(new DerivedEntity("valid"));

        Assert.True(result.IsSuccess);
        Assert.False(result.Failures.Any());
    }

    [Fact]
    public void Validation_success_when_no_invalid_conditions()
    {
        var result = new NoInvalidConditionsValidator().Validate(new Entity("valid"));

        Assert.True(result.IsSuccess);
        Assert.False(result.Failures.Any());
    }

    [Fact]
    public void Validation_object_extension()
    {
        var result = new Entity("valid").Validate(new NoInvalidConditionsValidator());

        Assert.True(result.IsSuccess);
        Assert.False(result.Failures.Any());
    }

    [Fact]
    public void Validation_object_builder_extension()
    {
        var result = new Entity("validate me")
            .Validate(validator =>
            {
                validator.CreateRule("StringProperty can't be empty", nameof(Entity.StringProperty))
                    .InvalidWhen(p => p.StringProperty.IsNullOrWhiteSpace());

                validator.CreateRule(string.Empty, nameof(Entity.StringProperty))
                    .InvalidWhen(p => !p.StringProperty.IsNullOrWhiteSpace())
                    .ExceptWhen(p => p.StringProperty.EndsWith("me"));
            });

        Assert.True(result.IsSuccess);
        Assert.False(result.Failures.Any());
    }

    [Fact]
    public void Validation_RuleBuilder_IsNullOrWhiteSpace_extension()
    {
        var result = new Entity("validate me")
            .Validate(validator =>
            {
                validator.CreateRule("StringProperty can't be empty", nameof(Entity.StringProperty))
                    .InvalidWhenNullOrWhiteSpace(p => p.StringProperty);
            });

        Assert.True(result.IsSuccess);
        Assert.False(result.Failures.Any());

        result = new Entity(" ")
            .Validate(validator =>
            {
                validator.CreateRule("StringProperty can't be empty", nameof(Entity.StringProperty))
                    .InvalidWhenNullOrWhiteSpace(p => p.StringProperty);
            });

        Assert.False(result.IsSuccess);
        Assert.True(result.Failures.Any());

        result = new Entity(string.Empty)
            .Validate(validator =>
            {
                validator.CreateRule("StringProperty can't be empty", nameof(Entity.StringProperty))
                    .InvalidWhenNullOrWhiteSpace(p => p.StringProperty);
            });

        Assert.False(result.IsSuccess);
        Assert.True(result.Failures.Any());

        result = new Entity(null!)
            .Validate(validator =>
            {
                validator.CreateRule("StringProperty can't be empty", nameof(Entity.StringProperty))
                    .InvalidWhenNullOrWhiteSpace(p => p.StringProperty);
            });

        Assert.False(result.IsSuccess);
        Assert.True(result.Failures.Any());
    }

    [Fact]
    public void Validation_RuleBuilder_string_IsNullOrEmpty_extension()
    {
        var result = new Entity("validate me")
            .Validate(validator =>
            {
                validator.CreateRule("StringProperty can't be empty", nameof(Entity.StringProperty))
                    .InvalidWhenNullOrEmpty(p => p.StringProperty);
            });

        Assert.True(result.IsSuccess);
        Assert.False(result.Failures.Any());

        result = new Entity(" ")
            .Validate(validator =>
            {
                validator.CreateRule("StringProperty can't be empty", nameof(Entity.StringProperty))
                    .InvalidWhenNullOrEmpty(p => p.StringProperty);
            });

        Assert.True(result.IsSuccess);
        Assert.False(result.Failures.Any());

        result = new Entity(string.Empty)
            .Validate(validator =>
            {
                validator.CreateRule("StringProperty can't be empty", nameof(Entity.StringProperty))
                    .InvalidWhenNullOrEmpty(p => p.StringProperty);
            });

        Assert.False(result.IsSuccess);
        Assert.True(result.Failures.Any());

        result = new Entity(null!)
            .Validate(validator =>
            {
                validator.CreateRule("StringProperty can't be empty", nameof(Entity.StringProperty))
                    .InvalidWhenNullOrEmpty(p => p.StringProperty);
            });

        Assert.False(result.IsSuccess);
        Assert.True(result.Failures.Any());
    }

    [Fact]
    public void Validation_RuleBuilder_collection_IsNullOrEmpty_extension()
    {
        var result = new Entity(string.Empty)
        {
            CollectionProperty = ["item1"]
        }
            .Validate(validator =>
            {
                validator.CreateRule("CollectionProperty can't be empty", nameof(Entity.CollectionProperty))
                    .InvalidWhenNullOrEmpty(p => p.CollectionProperty);
            });

        Assert.True(result.IsSuccess);
        Assert.False(result.Failures.Any());

        result = new Entity(string.Empty)
        {
            CollectionProperty = []
        }
            .Validate(validator =>
            {
                validator.CreateRule("CollectionProperty can't be empty", nameof(Entity.CollectionProperty))
                    .InvalidWhenNullOrEmpty(p => p.CollectionProperty);
            });

        Assert.False(result.IsSuccess);
        Assert.True(result.Failures.Any());

        result = new Entity(string.Empty)
        {
            CollectionProperty = null!
        }
            .Validate(validator =>
            {
                validator.CreateRule("CollectionProperty can't be empty", nameof(Entity.CollectionProperty))
                    .InvalidWhenNullOrEmpty(p => p.CollectionProperty);
            });

        Assert.False(result.IsSuccess);
        Assert.True(result.Failures.Any());
    }

    [Fact]
    public void Validation_RuleBuilder_object_IsNull_extension()
    {
        var result = new Entity(string.Empty)
        {
            CollectionProperty = ["item1"]
        }
            .Validate(validator =>
            {
                validator.CreateRule("CollectionProperty can't be empty", nameof(Entity.CollectionProperty))
                    .InvalidWhenNull(p => p.CollectionProperty);
            });

        Assert.True(result.IsSuccess);
        Assert.False(result.Failures.Any());

        result = new Entity(string.Empty)
        {
            CollectionProperty = null!
        }
            .Validate(validator =>
            {
                validator.CreateRule("CollectionProperty can't be empty", nameof(Entity.CollectionProperty))
                    .InvalidWhenNull(p => p.CollectionProperty);
            });

        Assert.False(result.IsSuccess);
        Assert.True(result.Failures.Any());
    }

    [Fact]
    public void CreateRuleForEach_fails_once_for_every_item_in_error()
    {
        var order = new Order("o", [new(1, 1, "a"), new(2, null, "b"), new(3, 0, "c"), new(4, null, "d")]);

        var result = order.Validate(validator =>
        {
            validator.CreateRuleForEach(o => o.Lines, line => new Failure("Quantity is required.", $"lines-{line.Id}-quantity"))
                .InvalidWhen(line => line.Quantity is null);
        });

        Assert.True(result.IsFailed);
        Assert.Equal(["lines-2-quantity", "lines-4-quantity"], result.Failures.Select(f => f.UiHandle));
        Assert.All(result.Failures, f => Assert.Equal("Quantity is required.", f.Message));
    }

    [Fact]
    public void CreateRuleForEach_passes_the_index_of_the_item_in_error()
    {
        var order = new Order("o", [new(10, 1, "a"), new(20, null, "b"), new(30, 1, "c"), new(40, null, "d")]);

        var result = order.Validate(validator =>
        {
            validator.CreateRuleForEach(o => o.Lines, (line, index) => new Failure($"Line {index + 1} needs a quantity.", $"lines[{index}]"))
                .InvalidWhen(line => line.Quantity is null);
        });

        Assert.Equal(["Line 2 needs a quantity.", "Line 4 needs a quantity."], result.Failures.Select(f => f.Message));
        Assert.Equal(["lines[1]", "lines[3]"], result.Failures.Select(f => f.UiHandle));
    }

    [Fact]
    public void CreateRuleForEach_passes_when_every_item_is_valid_or_there_are_no_items()
    {
        void Configure(RuleValidatorInternal<Order> validator)
        {
            validator.CreateRuleForEach(o => o.Lines, line => new Failure("Quantity is required.", $"lines-{line.Id}"))
                .InvalidWhen(line => line.Quantity is null);
        }

        Assert.True(new Order("o", [new(1, 1, "a"), new(2, 5, "b")]).Validate(Configure).IsSuccess);
        Assert.True(new Order("o", []).Validate(Configure).IsSuccess);
        Assert.True(new Order("o", null).Validate(Configure).IsSuccess);
    }

    [Fact]
    public void CreateRuleForEach_invalid_conditions_are_ORd_and_suppress_conditions_apply_per_item()
    {
        var order = new Order("o", [new(1, null, "skip"), new(2, 0, "a"), new(3, null, "b"), new(4, 5, "c")]);

        var result = order.Validate(validator =>
        {
            validator.CreateRuleForEach(o => o.Lines, line => new Failure("Quantity must be 1 or greater.", $"lines-{line.Id}"))
                .InvalidWhen(line => line.Quantity is null)
                .InvalidWhen(line => line.Quantity <= 0)
                .ExceptWhen(line => line.Note == "skip");
        });

        Assert.Equal(["lines-2", "lines-3"], result.Failures.Select(f => f.UiHandle));
    }

    [Fact]
    public void CreateRuleForEach_works_with_the_rule_builder_extensions_on_the_item()
    {
        var order = new Order("o", [new(1, 1, "ok"), new(2, 1, " "), new(3, 1, null)]);

        var result = order.Validate(validator =>
        {
            validator.CreateRuleForEach(o => o.Lines, line => new Failure("Note is required.", $"lines-{line.Id}-note"))
                .InvalidWhenNullOrWhiteSpace(line => line.Note!);
        });

        Assert.Equal(["lines-2-note", "lines-3-note"], result.Failures.Select(f => f.UiHandle));
    }

    [Fact]
    public void CreateRuleForEach_failures_combine_with_other_rules_in_rule_order()
    {
        var order = new Order(string.Empty, [new(1, null, "a"), new(2, null, "b")]);

        var result = order.Validate(validator =>
        {
            validator.CreateRule("Name is required.", "name")
                .InvalidWhenNullOrWhiteSpace(o => o.Name);

            validator.CreateRuleForEach(o => o.Lines, line => new Failure("Quantity is required.", $"lines-{line.Id}"))
                .InvalidWhen(line => line.Quantity is null);

            validator.CreateRule("Lines are required.", "lines")
                .InvalidWhen(o => o.Lines is null or { Count: 0 });
        });

        Assert.Equal(["name", "lines-1", "lines-2"], result.Failures.Select(f => f.UiHandle));
    }

    [Fact]
    public void CreateRuleForEach_can_be_used_from_a_validator_class_and_the_validator_is_reusable()
    {
        var validator = new OrderLinesValidator();

        var first = validator.Validate(new Order("o", [new(1, null, "a"), new(2, 1, "b")]));
        var second = validator.Validate(new Order("o", [new(3, 1, "a"), new(4, null, "b")]));
        var third = validator.Validate(new Order("o", [new(5, 1, "a")]));

        Assert.Equal(["lines-1-quantity"], first.Failures.Select(f => f.UiHandle));
        Assert.Equal(["lines-4-quantity"], second.Failures.Select(f => f.UiHandle));
        Assert.True(third.IsSuccess);
    }

    [Fact]
    public void CreateRuleForEach_validates_its_arguments()
    {
        var order = new Order("o", []);

        Assert.Throws<ArgumentNullException>(() => order.Validate(validator =>
            validator.CreateRuleForEach<OrderLine>(null!, line => new Failure("x", "x"))));

        Assert.Throws<ArgumentNullException>(() => order.Validate(validator =>
            validator.CreateRuleForEach(o => o.Lines, (Func<OrderLine, IFailure>)null!)));

        Assert.Throws<ArgumentNullException>(() => order.Validate(validator =>
            validator.CreateRuleForEach(o => o.Lines, (Func<OrderLine, int, IFailure>)null!)));
    }

    private sealed record OrderLine(int Id, int? Quantity, string? Note);

    private sealed record Order(string Name, List<OrderLine>? Lines);

    private sealed class OrderLinesValidator : RuleValidatorAbstract<Order>
    {
        public OrderLinesValidator()
        {
            CreateRuleForEach(order => order.Lines, line => new Failure("Quantity is required.", $"lines-{line.Id}-quantity"))
                .InvalidWhen(line => line.Quantity is null);
        }
    }

    private class Entity
    {
        public Entity(string stringProperty)
        {
            StringProperty = stringProperty;
        }

        public string StringProperty { get; }
        public List<string> CollectionProperty { get; set; } = [];
    }

    private class DerivedEntity : Entity
    {
        public DerivedEntity(string stringProperty) : base(stringProperty) { }
    }

    private class TruthTableParams
    {
        public TruthTableParams(bool isInvalid1, bool isInvalid2, bool isSuppressed1, bool isSuppressed2)
        {
            IsInvalid1 = isInvalid1;
            IsInvalid2 = isInvalid2;
            IsSuppressed1 = isSuppressed1;
            IsSuppressed2 = isSuppressed2;
        }

        public bool IsInvalid1 { get; }
        public bool IsInvalid2 { get; }
        public bool IsSuppressed1 { get; }
        public bool IsSuppressed2 { get; }
    }

    private class TruthTableValidator : RuleValidatorAbstract<TruthTableParams>
    {
        public TruthTableValidator()
        {
            CreateRule(new Failure("validation invalid", "someField"))
                .InvalidWhen(p => p.IsInvalid1)
                .InvalidWhen(p => p.IsInvalid2)
                .ExceptWhen(p => p.IsSuppressed1)
                .ExceptWhen(p => p.IsSuppressed2);
        }
    }

    private class FailureBuilderValidator : RuleValidatorAbstract<Entity>
    {
        public FailureBuilderValidator()
        {
            CreateRule(v => new Failure($"{v.StringProperty}", $"{nameof(v.StringProperty)}"))
                .InvalidWhen(v => v.StringProperty == "invalid");
        }
    }

    private class NoInvalidConditionsValidator : RuleValidatorAbstract<Entity>
    {
        public NoInvalidConditionsValidator()
        {
            CreateRule(nameof(Entity.StringProperty), nameof(Entity.StringProperty));
        }
    }
}
