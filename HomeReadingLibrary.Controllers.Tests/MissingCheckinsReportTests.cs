using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FakeItEasy;
using HomeReadingLibrary.Controllers.Controllers;
using HomeReadingLibrary.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;
using Xunit;

namespace HomeReadingLibrary.Controllers.Tests
{
    public class MissingCheckinsReportTests
    {
        [Fact]
        public async Task Report_SelectsNextCheckoutAndReturnsItsVolunteer()
        {
            var database = A.Fake<IMongoDatabase>();
            var collection = A.Fake<IMongoCollection<BsonDocument>>();
            var cursor = A.Fake<IAsyncCursor<BsonDocument>>();
            A.CallTo(() => database.GetCollection<BsonDocument>("bookscheckedout", null)).Returns(collection);
            A.CallTo(() => cursor.MoveNextAsync(A<CancellationToken>._))
                .ReturnsNextFromSequence(Task.FromResult(true), Task.FromResult(false));
            A.CallTo(() => cursor.Current).Returns(new List<BsonDocument>
            {
                new BsonDocument { { "bookCopyBarCode", "B1" }, { "possibleVolunteer", "Jane" } },
                new BsonDocument { { "bookCopyBarCode", "B2" } }
            });

            PipelineDefinition<BsonDocument, BsonDocument> capturedPipeline = null;
            A.CallTo(() => collection.Aggregate(
                    A<PipelineDefinition<BsonDocument, BsonDocument>>._,
                    A<AggregateOptions>._,
                    A<CancellationToken>._))
                .Invokes((PipelineDefinition<BsonDocument, BsonDocument> pipeline, AggregateOptions options, CancellationToken token) => capturedPipeline = pipeline)
                .Returns(cursor);

            var response = Assert.IsType<OkObjectResult>(await new ReportsController(database).GetMissingCheckins());
            var items = Assert.IsType<List<MissingCheckinReportItem>>(response.Value.GetType().GetProperty("Data").GetValue(response.Value));
            Assert.Equal("Jane", items[0].PossibleVolunteer);
            Assert.Null(items[1].PossibleVolunteer);

            var stages = capturedPipeline.Render(new RenderArgs<BsonDocument>(
                BsonSerializer.LookupSerializer<BsonDocument>(), BsonSerializer.SerializerRegistry)).Documents;
            var lookup = stages[1]["$lookup"].AsBsonDocument;
            var nextCheckoutPipeline = lookup["pipeline"].AsBsonArray;
            Assert.Equal(new BsonDocument { { "checkedOutDate", 1 }, { "createdDate", 1 }, { "_id", 1 } },
                nextCheckoutPipeline[1]["$sort"].AsBsonDocument);
            Assert.Equal(1, nextCheckoutPipeline[2]["$limit"].AsInt32);
            Assert.Equal("$nextCheckout.checkOutBy.name", stages[3]["$project"]["possibleVolunteer"].AsString);
        }
    }
}
