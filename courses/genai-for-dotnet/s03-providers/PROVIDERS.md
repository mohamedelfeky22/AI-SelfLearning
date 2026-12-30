# Providers: setup, cost and cleanup

| Provider | Cost | State in this repo |
|----------|------|--------------------|
| Ollama (local) | free | used and measured |
| Azure AI Foundry (`AzureOpenAI`) | paid, per token | code and unit tests only, never called: not configured |
| GitHub Models | n/a | retired, not supported |

Azure steps below come from Microsoft Learn (read on 2026-12-30). **I have not run them**, and
portal labels change often.

## Ollama

1. Install from <https://ollama.com/download>.
2. `ollama pull llama3.2`
3. Check: `ollama list`. The API listens on `http://localhost:11434`.
4. Another model: `dotnet run --project Providers -- --Ollama:Model qwen2.5:7b-instruct-q4_K_M`

No key, no account. Nothing to turn off; `ollama ps` shows what is still loaded in memory.

## GitHub Models (retired)

GitHub Models was
[retired on 30 July 2026](https://github.blog/changelog/2026-07-01-github-models-is-being-fully-retired-on-july-30-2026).
There is nothing to set up, and there is no reason to create a token for it. Course material
that asks for a personal access token with the `models:read` scope is out of date. If you made
such a token, delete it under GitHub > Settings > Developer settings.

## Azure AI Foundry

You need an Azure subscription.

1. **Resource.** Azure portal > *Create a resource* > **Azure OpenAI** > *Create*. Choose the
   subscription, a new resource group (one group only for this test makes cleanup easy), region,
   name and the Standard pricing tier.
2. **Region.** Pick one that lists the model you want for your deployment type. Availability
   differs between regions and models, so check before creating.
3. **Deployment.** In the Foundry portal open the resource > *Deployments* > *Deploy model* >
   *Deploy base model*. Choose a small chat model. Set a deployment name and the type
   **Global Standard** (billed per token). Do **not** pick a *Provisioned* type: that is
   reserved capacity, billed whether you use it or not.
4. **Endpoint and key.** On the resource page, under keys and endpoint.
5. **Configure this app** (from `s03-providers/`):

   ```powershell
   dotnet user-secrets set "AzureOpenAI:ApiKey" "<key>" --project Providers
   $env:AzureOpenAI__Endpoint = "https://<resource-name>.openai.azure.com"
   $env:AzureOpenAI__Deployment = "<deployment-name>"
   dotnet run --project Providers -- --IncludePaid true   # this costs money
   ```

The app uses the `/openai/v1/` endpoint with the plain OpenAI client, and the deployment name as
the model name. The key is read only from user-secrets.

CLI version of steps 1 and 3 (Azure CLI is not installed on my machine):

```powershell
az group create --name <group> --location <region>
az cognitiveservices account create --name <resource> --resource-group <group> --location <region> --kind OpenAI --sku s0 --custom-domain <resource>
az cognitiveservices account deployment create --name <resource> --resource-group <group> --deployment-name <deployment> --model-name <model> --model-version <version> --model-format OpenAI --sku-name GlobalStandard --sku-capacity 1
```

## Cost notes

- Standard and Global Standard deployments are billed per input and output token. The price
  depends on the model: check the pricing shown before you deploy. No price is quoted here.
- One benchmark run is 5 calls with at most 300 output tokens each. The Ollama run used 219
  input and 164 output tokens; another model will count differently.
- Azure **budgets only send alerts. They do not block requests** or stop spending.
- The key gives anyone who has it the right to spend your money. Keep it in user-secrets, and
  regenerate it if it leaks.

## Turn it off after testing

- [ ] Delete the deployment:
      `az cognitiveservices account deployment delete --name <resource> --resource-group <group> --deployment-name <deployment>`
- [ ] Delete the resource, or the whole resource group if it holds only this test
      (`az group delete --name <group>`).
- [ ] Purge the soft-deleted resource if you want the name back or had provisioned capacity:
      portal > *Manage deleted resources* > *Purge*. It can be recovered for 48 hours otherwise,
      and purging cannot be undone.
- [ ] Remove the local key: `dotnet user-secrets remove "AzureOpenAI:ApiKey" --project Providers`
- [ ] Remove the two `AzureOpenAI__*` environment variables.
- [ ] A day or two later, check *Cost Management* for charges.

## Sources

- [Create a resource and deploy a model](https://learn.microsoft.com/en-us/azure/ai-foundry/openai/how-to/create-resource)
- [Deployment types](https://learn.microsoft.com/en-us/azure/foundry/foundry-models/concepts/deployment-types)
- [Recover or purge deleted resources](https://learn.microsoft.com/en-us/azure/ai-services/recover-purge-resources)
- [Plan and manage costs](https://learn.microsoft.com/en-us/azure/foundry/concepts/manage-costs)
