using System;
using System.Data.SqlClient;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Bulkins.Tests
{
    [TestClass]
    public class BulkinsTest
    {
        [TestMethod]
        public void BulkInsertReadsQuotedValues()
        {
            WithSqlServer((connection, transaction, path) =>
            {
                File.WriteAllText(path, "Id,Label\r\n1,\"a,\"\"b\"\"\"\r\n");
                connection.ExecuteBulkInsert(new BulkInsertOperation().From(path).To("#BulkinsTest"), transaction);
                using (var cmd = new SqlCommand("SELECT Label FROM #BulkinsTest WHERE Id = 1", connection, transaction))
                    Assert.AreEqual("a,\"b\"", cmd.ExecuteScalar());
            });
        }

        [TestMethod]
        public void ExportDoublesQuotesAndDoesNotLeaveAnEmptyTrailingColumn()
        {
            WithSqlServer((connection, transaction, path) =>
            {
                using (var cmd = new SqlCommand("SELECT CAST(1 AS int) AS Id, N'a,\"b\"' AS Label", connection, transaction))
                    cmd.ExportTo(new Bulkins.FileInfo(path, true, "||"));

                CollectionAssert.AreEqual(
                    new[] { "\"Id\"||\"Label\"", "\"1\"||\"a,\"\"b\"\"\"" },
                    File.ReadAllLines(path));
            });
        }

        private static void WithSqlServer(Action<SqlConnection, SqlTransaction, string> run)
        {
            var connectionString = Environment.GetEnvironmentVariable("BULKINS_TEST_CONNECTION_STRING");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                Assert.Inconclusive("Set BULKINS_TEST_CONNECTION_STRING to an isolated SQL Server test database.");
                return;
            }

            var path = Path.GetTempFileName();
            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    using (var transaction = connection.BeginTransaction())
                    {
                        using (var cmd = new SqlCommand(
                            "CREATE TABLE #BulkinsTest (Id int NOT NULL, Label nvarchar(100) NOT NULL)", connection, transaction))
                            cmd.ExecuteNonQuery();
                        run(connection, transaction, path);
                        transaction.Rollback();
                    }
                }
            }
            finally
            {
                File.Delete(path);
            }
        }
    }
}
