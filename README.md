# bubbledataupdate

A small .NET console app that cleans up `description` fields on `Job` records
in a Bubble.io app, via the [Bubble Data API](https://manual.bubble.io/core-resources/api/the-bubble-api/the-data-api/data-api-requests).

It fetches every record of the configured type, trims leading/trailing
whitespace from the description, and patches back only the records that
actually changed.

## Setup

1. In your Bubble app, go to **Settings → API** and enable the Data API.
   Generate a private API token with read/write access to the `Job` type.
2. Copy the example config and fill in your values:

   ```
   cp UpdateJobData/appsettings.json.example UpdateJobData/appsettings.json
   ```

   ```json
   {
     "Bubble": {
       "BaseUrl": "https://your-app.bubbleapps.io/version-test",
       "ApiToken": "your-private-api-token",
       "TypeName": "Job"
     }
   }
   ```

   `appsettings.json` is git-ignored — your token never gets committed.

## Usage

Preview what would change, without writing anything:

```
dotnet run --project UpdateJobData -- --dry-run
```

Apply the changes:

```
dotnet run --project UpdateJobData
```

Output is a per-record `before -> after` log followed by a summary
(updated / unchanged / failed counts). A failed patch on one record doesn't
stop the rest from processing.

## Notes

- Test against a `version-test` (staging) Bubble environment before pointing
  this at production data.
- The Postman collection ([Bubble Data API.postman_collection.json](Bubble%20Data%20API.postman_collection.json))
  documents the underlying Bubble Data API endpoints this app calls.

## License

[MIT](LICENSE)
