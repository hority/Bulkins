# Bulkins

.NET FrameworkでSQL Serverに区切りテキストを取り込んだり、クエリ結果を書き出したりするC#の小さなライブラリです。取り込みには `SqlBulkCopy` を使用し、既存の `SqlConnection` とトランザクションを渡せます。

## 実行例

この例は検証用DBに `dbo.ImportStaging` をあらかじめ作成し、CSVの列数・順序・型に合わせている前提です。最初の行はヘッダーとして扱います。

```csharp
using System;
using System.Data.SqlClient;
using Bulkins;

// Inside a method. Supply the connection string outside source control.
var connectionString = Environment.GetEnvironmentVariable("BULKINS_CONNECTION_STRING");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException("Set BULKINS_CONNECTION_STRING.");

using (var connection = new SqlConnection(connectionString))
{
    connection.Open();

    using (var transaction = connection.BeginTransaction())
    {
        var import = new BulkInsertOperation()
            .From("input.csv")
            .To("dbo.ImportStaging");
        connection.ExecuteBulkInsert(import, transaction);
        transaction.Commit();
    }

    using (var command = new SqlCommand(
        "SELECT Id, Label FROM dbo.ImportStaging", connection))
    {
        command.ExportTo("output.csv");
    }
}
```

## 使う前に

- `ExportTo` は同名ファイルを上書きします。別のファイルを指定して結果を確認してください。
- 一括取り込みは入力全体をメモリに載せます。大きいファイルでは分割やストリーミングの検討が必要です。
- 接続文字列はコミットせず、取り込み先やSQL文はアプリ側で固定してください。利用者から受け取った文字列をそのまま渡さないでください。
- 外部から受け取った値をCSVに出力する場合、表計算ソフトで開く前の無害化は呼び出し側で行ってください。

## ビルドと検証

元のプロジェクトは Windows／Visual Studio と .NET Framework 4.5.2 を想定した旧形式です。現行アプリでそのまま採用する前に、サポート対象の.NET・SQLクライアントへの移行を検討してください。

MSTestの統合テストは `BULKINS_TEST_CONNECTION_STRING` を設定した場合のみ実行します。**本番ではなく専用の検証用DB**を使ってください。テストではセッション内の一時テーブルを使い、トランザクションをロールバックします。
