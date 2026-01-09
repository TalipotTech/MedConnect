# Claude API Credit Monitoring

## Overview
This feature tracks Claude API usage and provides estimated cost information to help monitor your API credits.

## API Endpoints

### 1. Get Usage Statistics (Admin Only)
```
GET /api/ClaudeUsage/stats
Authorization: Bearer <admin-token>
```

**Response:**
```json
{
  "startDate": "2026-01-08T00:00:00Z",
  "lastUpdated": "2026-01-08T12:30:00Z",
  "daysTracked": 5,
  "totalRequests": 145,
  "totalInputTokens": 45230,
  "totalOutputTokens": 23450,
  "totalTokens": 68680,
  "estimatedCostUSD": 0.87,
  "averageCostPerRequest": 0.006,
  "modelBreakdown": [
    {
      "modelName": "claude-3-5-sonnet-20241022",
      "requestCount": 145,
      "inputTokens": 45230,
      "outputTokens": 23450,
      "totalTokens": 68680
    }
  ],
  "warningMessage": null
}
```

### 2. Get Quick Summary
```
GET /api/ClaudeUsage/summary
Authorization: Bearer <admin-token>
```

**Response:**
```json
{
  "totalRequests": 145,
  "estimatedCost": 0.87,
  "lastUpdated": "2026-01-08T12:30:00Z",
  "status": "healthy"  // healthy, warning, or critical
}
```

### 3. Reset Statistics (Admin Only)
```
POST /api/ClaudeUsage/reset
Authorization: Bearer <admin-token>
```

## How It Works

1. **Automatic Tracking**: Every Claude API call automatically records:
   - Input tokens used
   - Output tokens generated
   - Model used
   - Timestamp

2. **Cost Estimation**: Based on current pricing:
   - **Claude 3.5 Sonnet**: $3/M input tokens, $15/M output tokens
   - **Claude 3.5 Haiku**: $1/M input tokens, $5/M output tokens
   
3. **Storage**: Usage data is stored in memory cache (resets on API restart)

4. **Status Levels**:
   - **Healthy**: < $0.50 estimated cost
   - **Warning**: $0.50 - $1.00 estimated cost
   - **Critical**: > $1.00 estimated cost

## Checking Actual Claude Credits

**Important**: This feature only tracks *estimated* spending based on token usage. 

To check your **actual credit balance**:

1. Go to **Anthropic Console**: https://console.anthropic.com/
2. Click **"Settings"** → **"Billing"**
3. View your current credit balance and usage

## Adding Credits

1. In Anthropic Console, go to **Billing**
2. Click **"Add credits"** or **"Purchase credits"**
3. Enter amount (minimum $5-$10)
4. Complete payment
5. Credits are added instantly

## Limitations

- ⚠️ **Estimates only**: Actual costs may vary slightly
- ⚠️ **Memory-based**: Stats reset when API restarts
- ⚠️ **No real-time balance**: Doesn't query Anthropic API for actual balance
- ⚠️ **Admin only**: Regular users cannot access these endpoints

## Example Usage in Frontend

```dart
// Check usage summary
final response = await apiClient.get('/ClaudeUsage/summary');
final usage = response.data;

if (usage['status'] == 'critical') {
  showDialog(
    context: context,
    builder: (context) => AlertDialog(
      title: Text('Low Credits'),
      content: Text('Claude API credits are running low. Current estimated cost: \$${usage['estimatedCost']}'),
      actions: [
        TextButton(
          child: Text('Add Credits'),
          onPressed: () {
            // Open Anthropic Console
            launchUrl(Uri.parse('https://console.anthropic.com/settings/billing'));
          },
        ),
      ],
    ),
  );
}
```

## Monitoring Best Practices

1. **Check regularly**: Review stats daily if using heavily
2. **Set alerts**: Configure notifications when cost exceeds thresholds
3. **Track per feature**: Monitor which features consume most tokens
4. **Optimize prompts**: Reduce token usage where possible
5. **Use cheaper models**: Switch to Haiku for non-critical features

## Troubleshooting

**Q: Stats show $0 despite API calls**
- Check that API is receiving token usage in responses
- Verify ClaudeUsageMonitorService is properly injected

**Q: Stats reset unexpectedly**
- API restart clears memory cache
- Consider adding database persistence for long-term tracking

**Q: Actual costs don't match estimates**
- Anthropic may have updated pricing
- Update pricing constants in ClaudeUsageMonitorService.cs
