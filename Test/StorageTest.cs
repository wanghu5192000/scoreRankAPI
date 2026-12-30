using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Model;
using static System.Formats.Asn1.AsnWriter;

namespace Test
{
    public class StorageTest
    {
        [SetUp]
        public void Setup()
        {
        
        }

        //do not share state between each test case
        [TearDown] 
        public void TearDown() 
        {
            Storage.Clear();
            Model.Index.MaxPartitionSize = Model.Index.DefaultMaxPartitionSize;
        }

        [Test]
        [TestCase(12345678,1001)]
        [TestCase(12345678, 1002)]
        [TestCase(12345678, -1001)]
        [TestCase(12345678, -1002)]
        public void ShowException(Int64 custId,decimal score)
        {
            Assert.Throws<ArgumentException>(() => { Storage.UpdateScore(custId, score); });
        }

        [TestCase(12345678, 1000)]
        [TestCase(12345678, 999)]
        [TestCase(12345678, -1000)]
        [TestCase(12345678, -999)]
        public void ShowNoException(Int64 custId, decimal score)
        {
            Assert.DoesNotThrow(() => { Storage.UpdateScore(custId, score); });
        }

        [Test]
        [TestCase(12345678,30.3,ExpectedResult=30.3)]
        [TestCase(12345678, -20, ExpectedResult = -20)]
        [TestCase(12345678, 1000, ExpectedResult = 1000)]
        [TestCase(12345678, -1000, ExpectedResult = -1000)]
        public decimal CustomerInsertTest(Int64 custId, decimal score)
        {
            return Storage.UpdateScore(custId, score);
        }

        [Test]
        [TestCase(12345678, 30.3, -30.3, ExpectedResult = 0)]
        [TestCase(12345679, 1000, 1000, ExpectedResult = 2000)]
        [TestCase(12345670, -1000, -1000, ExpectedResult = -2000)]
        public decimal CustomerUpdateTest(Int64 custId, decimal oldScore, decimal addScore)
        {
            Storage.UpdateScore(custId, oldScore);
            return Storage.UpdateScore(custId, addScore);
        }

       [Test]
        [TestCase(123456789,20,ExpectedResult =1)]
       public int RankTest(Int64 custId,decimal score)
        {
            Storage.UpdateScore(custId, score);
            List<LeaderboardItem> boards = Storage.GetCustomerRankByID(custId, 2, 2);
            Assert.That(boards != null);
            Assert.That(boards.Count == 1);
            return boards[0].Rank;
        }

        [Test]
        [TestCase(123456789, 20,123456788,20, ExpectedResult = 2)]
        public int RanksWithSameScoreTest(Int64 custId1, decimal score1, Int64 custId2, decimal score2)
        {
            Storage.UpdateScore(custId1, score1);
            Storage.UpdateScore(custId2, score2);
            List<LeaderboardItem> boards = Storage.GetCustomerRankByID(123456789);
            Assert.That(boards != null);
            Assert.That(boards.Count == 1);
            return boards[0].Rank;
        }

        [Test]
        [TestCase(123456789, 19.9, 123456788, 20, ExpectedResult = 2)]
        public int RanksTestWithDiffScore(Int64 custId1, decimal score1, Int64 custId2, decimal score2)
        {
            Storage.UpdateScore(custId1, score1);
            Storage.UpdateScore(custId2, score2);
            List<LeaderboardItem> boards = Storage.GetCustomerRankByID(custId1);
            Assert.That(boards != null);
            Assert.That(boards.Count == 1);
            return boards[0].Rank;
        }

        [Test]
        [TestCase(1234567,30,12345678,ExpectedResult =0)]
        public int RankNotFoundTest(Int64 custId1,decimal score,Int64 custId2)
        {
            Storage.UpdateScore(custId1, score);
            List<LeaderboardItem> boards = Storage.GetCustomerRankByID(custId2);
            Assert.That(boards != null);
            return boards.Count;
        }

        [Test]
        public void RankRangeTest()
        {
            Int64[] custIds = new Int64[10];
            decimal[] decimals = new decimal[10];
            int[] signs = new int[2] { -1, 1 };
            Random rnd = new Random();
            Int64 startId = rnd.NextInt64(0, Int64.MaxValue);

            for (int i = 0; i < custIds.Length; i++)
            {
                custIds[i] = startId++;
            }

            for(int j = 0; j < decimals.Length; j++)
            {
                decimals[j] = Convert.ToDecimal((rnd.NextDouble() * 1000 * signs[rnd.Next(0, 2)]).ToString(".0"));
            }

            for(int i = 0; i < custIds.Length; i++)
            {
                Storage.UpdateScore(custIds[i], decimals[i]);
            }

            decimal max = decimals.Max();
            List<LeaderboardItem> boards = Storage.GetLdboardByRange(1, custIds.Length);

            if (max <= 0)
            {
                Assert.That(boards.Count == 0);
            }
            else
            {
                Assert.That(boards[0].Rank == 1);
                Assert.That(boards[0].Score == max);
            }
        }

        [Test]
        [TestCase(12345678,15,12345679,12,12345670,11)]
        public void RankByCustIdTest(Int64 custId1,decimal score1,Int64 custId2, decimal score2, Int64 custId3, decimal score3)
        {
            Storage.UpdateScore(custId1,score1);
            Storage.UpdateScore(custId2, score2);
            Storage.UpdateScore(custId3, score3);

            List<LeaderboardItem> items = Storage.GetCustomerRankByID(custId2, 1, 1);

            Assert.That(items.Count == 3);
            Assert.That(items[0].Rank == 1);
            Assert.That(items[1].Rank == 2);
            Assert.That(items[2].Rank == 3);

            Assert.That(items[1].CustomerID == custId2.ToString());
        }

        [Test]
        public void MoveFromOnePartitionToAnotherTest()
        {
            Model.Index.MaxPartitionSize = 4;
            FillSequentialCustomers(8);

            // Customer 1 starts at score 1, in the lowest partition, then climbs to the top.
            Storage.UpdateScore(1, 10);
            Storage.UpdateScore(1, 20);

            List<LeaderboardItem> boards = Storage.GetCustomerRankByID(1);
            Assert.That(boards.Count, Is.EqualTo(1));
            Assert.That(boards[0].Rank, Is.EqualTo(1));
            Assert.That(Storage.PartitionCount(), Is.GreaterThan(1));
        }

        [Test]
        public void MoveFromOnePartitionToAnother2Test()
        {
            Model.Index.MaxPartitionSize = 4;
            FillSequentialCustomers(8);

            Storage.UpdateScore(100, 800);
            Storage.UpdateScore(100, -300);
            Assert.That(Storage.GetCustomerRankByID(100).Count, Is.EqualTo(1));

            Storage.UpdateScore(100, -300);
            Storage.UpdateScore(100, -300);

            List<LeaderboardItem> boards = Storage.GetCustomerRankByID(100);
            Assert.That(boards.Count, Is.EqualTo(0));
        }

        [Test]
        [TestCase(4, ExpectedResult = 1)]
        public int PartitionCountOneTest(int size)
        {
            Model.Index.MaxPartitionSize = 4;
            return FillSequentialCustomers(size);
        }

        [Test]
        [TestCase(5, ExpectedResult = 2)]
        public int PartitionCountTwoTest(int size)
        {
            Model.Index.MaxPartitionSize = 4;
            return FillSequentialCustomers(size);
        }

        [Test]
        [TestCase(8, ExpectedResult = 3)]
        public int PartitionCountThreeTest(int size)
        {
            Model.Index.MaxPartitionSize = 4;
            return FillSequentialCustomers(size);
        }

        [Test]
        public void EqualScorePartitionsDoNotBecomeEmptyTest()
        {
            Model.Index.MaxPartitionSize = 4;
            FillEqualScoreCustomers(20, 10);

            Assert.That(Storage.PartitionCount(), Is.GreaterThan(1));
            Assert.That(Storage.PartitionCount(), Is.LessThanOrEqualTo(10));

            List<LeaderboardItem> boards = Storage.GetLdboardByRange(1, 20);
            Assert.That(boards.Count, Is.EqualTo(20));
            for (int i = 0; i < boards.Count; i++)
            {
                Assert.That(boards[i].CustomerID, Is.EqualTo((i + 1).ToString()));
                Assert.That(boards[i].Score, Is.EqualTo(10));
                Assert.That(boards[i].Rank, Is.EqualTo(i + 1));
            }
        }

        [Test]
        public void EqualScoresSplitAcrossPartitionsUpdateTest()
        {
            Model.Index.MaxPartitionSize = 4;
            FillEqualScoreCustomers(20, 10);

            Storage.UpdateScore(10, 5);

            List<LeaderboardItem> boards = Storage.GetLdboardByRange(1, 20);
            Assert.That(boards.Count, Is.EqualTo(20));
            Assert.That(boards[0].CustomerID, Is.EqualTo("10"));
            Assert.That(boards[0].Score, Is.EqualTo(15));
            Assert.That(boards[0].Rank, Is.EqualTo(1));
            Assert.That(boards[1].CustomerID, Is.EqualTo("1"));
            Assert.That(boards[1].Rank, Is.EqualTo(2));
            Assert.That(boards[19].CustomerID, Is.EqualTo("20"));
            Assert.That(boards[19].Rank, Is.EqualTo(20));

            Storage.UpdateScore(10, -10);

            boards = Storage.GetLdboardByRange(1, 20);
            Assert.That(boards.Count, Is.EqualTo(20));
            Assert.That(boards[18].CustomerID, Is.EqualTo("20"));
            Assert.That(boards[18].Rank, Is.EqualTo(19));
            Assert.That(boards[19].CustomerID, Is.EqualTo("10"));
            Assert.That(boards[19].Score, Is.EqualTo(5));
            Assert.That(boards[19].Rank, Is.EqualTo(20));

            List<LeaderboardItem> neighbors = Storage.GetCustomerRankByID(10, 1, 0);
            Assert.That(neighbors.Count, Is.EqualTo(2));
            Assert.That(neighbors[0].CustomerID, Is.EqualTo("20"));
            Assert.That(neighbors[1].CustomerID, Is.EqualTo("10"));
        }

        [Test]
        public void DestinationPartitionIsSplitOnCrossPartitionUpdateTest()
        {
            Model.Index.MaxPartitionSize = 4;
            FillSequentialCustomers(8);
            int initialPartitions = Storage.PartitionCount();

            for (long id = 100; id < 120; id++)
            {
                Storage.UpdateScore(id, 1000);
            }

            Assert.That(Storage.PartitionCount(), Is.GreaterThan(initialPartitions));
            List<LeaderboardItem> boards = Storage.GetLdboardByRange(1, 28);
            Assert.That(boards.Count, Is.EqualTo(28));
            for (int i = 0; i < 20; i++)
            {
                Assert.That(boards[i].CustomerID, Is.EqualTo((100 + i).ToString()));
                Assert.That(boards[i].Rank, Is.EqualTo(i + 1));
            }
            for (int i = 20; i < 28; i++)
            {
                Assert.That(boards[i].CustomerID, Is.EqualTo((28 - i).ToString()));
                Assert.That(boards[i].Rank, Is.EqualTo(i + 1));
            }
        }

        /// <summary>
        /// Inserts customers 1..size with score equal to the id.
        /// With a partition limit of 4, 4 customers stay in one partition,
        /// 5 split into two, and 8 split into three.
        /// </summary>
        private int FillSequentialCustomers(int size)
        {
            for (int i = 1; i <= size; i++)
            {
                Storage.UpdateScore(i, i);
            }

            return Storage.PartitionCount();
        }

        private void FillEqualScoreCustomers(int size, decimal score)
        {
            for (int i = 1; i <= size; i++)
            {
                Storage.UpdateScore(i, score);
            }
        }
    }
}
