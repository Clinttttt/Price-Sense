**PriceSense CARCANMADCARLAN**

**Historical Commodity Price Intelligence  
and Forecasting Platform**

Project Concept and Functional Scope

| A local commodity price intelligence platform for CARCANMADCARLAN that transforms historical and newly collected market-price records into trends, comparisons, anomalies, seasonal patterns, volatility measures, price-pressure indicators, and short-term forecasts. |
|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|

*Focused on Carrascal, Cantilan, Madrid, Carmen, and Lanuza — designed
for practical local analytics today and expandable historical
intelligence in the future.*

# 1. Project Overview

**PriceSense CARCANMADCARLAN is a localized historical food and
agricultural commodity price analytics platform for the five
municipalities of Carrascal, Cantilan, Madrid, Carmen, and Lanuza.
Rather than functioning as a simple price dashboard or relying on
AI-generated interpretations, the platform analyzes historical and
continuously added price records using transparent and repeatable
statistical methods.**

Its purpose is to help users understand not only what a commodity costs
in a municipality today, but also how that price compares with its own
history, how prices differ among the five municipalities, how stable or
volatile a commodity has been, whether unusual changes are occurring,
and what short-term direction may be suggested by recent and seasonal
behavior.

The initial deployment is intentionally limited to CARCANMADCARLAN so
the project can be completed within a short development period while
still producing meaningful cross-municipality analytics. The database
and ingestion design should remain expandable so future records,
additional commodities, barangay-level sources, or other municipalities
can be added without rebuilding the core platform.

# 2. Core Objectives

- Preserve and organize historical and newly collected commodity price
  records from CARCANMADCARLAN.

- Convert raw historical data into understandable trends, comparisons,
  and statistical indicators.

- Identify seasonal behavior, volatility, unusual price movement, and
  price pressure.

- Support municipality-to-municipality and commodity-to-commodity
  comparison across Carrascal, Cantilan, Madrid, Carmen, and Lanuza.

- Provide short-term statistical forecasts that are clearly labeled as
  projections.

- Maintain data provenance so users can trace where imported information
  originated.

- Allow future datasets and additional geographic coverage to be
  imported without changing the platform’s core architecture.

# 3. Example Dataset

A simplified source dataset may contain fields such as date, commodity,
municipality, unit, and observed price. The actual implementation can
normalize these records for efficient historical querying and analytics.

| **Date** | **Commodity** | Municipality | **Price** |
|----------|---------------|--------------|-----------|
| Jan 2024 | Rice          | Cantilan     | ₱52       |
| Jan 2024 | Chicken       | Madrid       | ₱180      |
| Feb 2024 | Rice          | Cantilan     | ₱54       |
| Feb 2024 | Chicken       | Madrid       | ₱185      |

**Scalability principle: the MVP does not need 100,000 local records on
day one. It should be designed so that tens of thousands to 100,000+
observations can accumulate over time as prices are imported weekly,
monthly, or yearly. Historical records remain available for future
comparisons instead of being replaced.**

# 4. Data-to-Insight Flow

<table>
<colgroup>
<col style="width: 25%" />
<col style="width: 25%" />
<col style="width: 25%" />
<col style="width: 25%" />
</colgroup>
<thead>
<tr class="header">
<th>Local / Authorized<br />
Price Records</th>
<th><strong>Validation</strong></th>
<th><strong>Normalization</strong></th>
<th><strong>Historical Database</strong></th>
</tr>
</thead>
<tbody>
<tr class="odd">
<td><strong>Analytics Engine</strong></td>
<td><strong>Interactive Dashboard</strong></td>
<td><strong>Insights &amp; Forecasts</strong></td>
<td>Future Local Data Updates</td>
</tr>
</tbody>
</table>

# 5. Core Platform Features

## 5.1 Historical Price Explorer

- Users select a commodity, municipality, and date range to inspect
  complete historical price movement.

- Example: Rice → Cantilan → January 2024–September 2026.

- Users can compare selected periods within one municipality or compare
  the same commodity across the five CARCANMADCARLAN municipalities.

## 5.2 Price Trend Analytics

- The analytics layer calculates current price, historical average,
  month-to-month change, year-over-year change, historical minimum and
  maximum, and rolling averages.

- Example insight: “Rice increased by 7.8% compared with the same month
  last year.”

- These statements are generated from calculations rather than free-form
  text generation.

## 5.3 Historical Insight Engine

- The system generates deterministic and explainable insights directly
  from processed data.

- Examples include consecutive monthly increases, comparison against a
  multi-year average, new highs or lows within a selected period, and
  recurring seasonal behavior.

- Because each insight comes from defined rules and calculations, the
  same data produces the same result and can be traced back to its
  source values.

## 5.4 Seasonal Pattern Analysis

- The platform groups historical observations by month or recurring time
  period to determine whether certain commodities repeatedly increase or
  decrease during particular seasons.

- Example: December may historically be among the highest-price months
  for a commodity based on multi-year monthly averages.

- This adds analytical value beyond simply displaying a line chart.

## 5.5 Price Volatility Analysis

- PriceSense CARCANMADCARLAN measures how aggressively prices change
  over time and classifies commodities by relative volatility.

- Possible categories include Low, Moderate, High, and Very High
  volatility.

- This allows users to answer questions such as: “Which commodities have
  historically been the most unstable?”

## 5.6 Geographic Price Comparison

- Users can compare the same commodity across Carrascal, Cantilan,
  Madrid, Carmen, and Lanuza.

- The system can rank municipalities and calculate how far a selected
  municipality sits above or below the CARCANMADCARLAN comparison
  average.

- Example: “Cantilan is currently 6.4% above the CARCANMADCARLAN average
  for the selected commodity.”

## 5.7 Commodity Comparison

- Users can compare multiple commodities over the same historical
  period.

- This supports questions such as: “Which commodity increased the most
  over the last five years?” and “Which commodity remained relatively
  stable?”

## 5.8 Abnormal Price Change Detection

- The platform automatically flags price movements that differ
  significantly from normal historical behavior.

- Possible methods include percentage thresholds, standard deviation,
  Z-scores, or interquartile range (IQR).

- Example: “Warning: Onion increased 31% compared with the previous
  month and is significantly above its historical average.”

## 5.9 Price Pressure Indicator

- The platform combines recent trend, year-over-year change, rolling
  average, volatility, and seasonal behavior into a simple directional
  classification.

- Possible classifications: Declining, Stable, Moderate Upward Pressure,
  and Strong Upward Pressure.

- Unlike a black-box score, the contributing metrics remain visible so
  users can understand why a classification was produced.

## 5.10 Short-Term Statistical Forecasting

- PriceSense CARCANMADCARLAN can estimate near-term price direction
  using straightforward statistical methods such as moving averages,
  weighted moving averages, exponential smoothing, or linear trend
  projection.

- Forecasts should focus on short horizons such as one to three months
  and should always be labeled as projections rather than guaranteed
  future prices.

- The system can also compare past projections with actual historical
  observations to evaluate forecast error.

# 6. Example Price Intelligence Output

A commodity summary can combine multiple metrics into one concise
analytical view:

| **Commodity / Location**  | Rice — Cantilan              |
|---------------------------|------------------------------|
| **Current Price**         | ₱58.20/kg                    |
| **Year-over-Year Change** | +6.8%                        |
| **Month-to-Month Change** | +2.1%                        |
| **3-Month Trend**         | Upward                       |
| **Volatility**            | Low                          |
| **Price Pressure**        | **Moderate Upward Pressure** |

**Example generated interpretation:** “The current price is higher than
91% of recorded monthly prices during the selected historical period.”

# 7. Dashboard and Monitoring View

The main dashboard can summarize the current state of commodity prices
across CARCANMADCARLAN and highlight significant movements without
requiring users to manually inspect every commodity or municipality.

- Total historical records

- Commodities tracked

- Municipalities covered (5)

- Years of historical data

- Average price change

- Most increased commodity

- Most decreased commodity

- Most volatile commodity

- Commodities under strong price pressure

- Recently detected abnormal price changes

# 8. Data Provenance and Auditability

Each imported dataset should retain provenance information so that a
chart, insight, or forecast can be connected back to its source.
Recommended metadata includes:

- Source or provider

- Import date and time

- Dataset or release version

- Coverage period

- Record count

- Validation status

- Optional checksum or file identifier

This allows the platform to answer not only “What is the price?” but
also “Where did this information come from, and which dataset produced
this result?”

# 9. Future Dataset Support

The platform should not be tied to a single CSV or one-time dataset. A
small ingestion layer allows the same analytics engine to continue
working as new records arrive from the five municipalities.

**CSV / Excel Import: Upload structured price records from authorized
local sources and validate required columns, municipality, values,
units, and date formats.**

**Official API Integration (future/optional): Retrieve records from an
authorized public source if a suitable municipality-level API becomes
available. This is not required for the MVP.**

**Normalization:** Convert different source formats into one consistent
internal representation.

**Incremental Import: Add newer CARCANMADCARLAN price periods without
duplicating or replacing existing historical observations.**

**Reprocessing:** Recalculate analytics when corrected or revised source
data is imported.

# 10. Dataset Feasibility

For CARCANMADCARLAN-level analysis, the primary dataset should come from
actual municipal or market-level records from Carrascal, Cantilan,
Madrid, Carmen, and Lanuza. PSA retail-price datasets are useful as
official provincial or regional benchmarks, but they should not be
presented as municipality-level CARCANMADCARLAN data unless the source
explicitly provides that granularity.

**Recommended source strategy: local LGU / public-market / authorized
price records as the primary dataset; PSA OpenSTAT or other official
regional/provincial publications as benchmark and validation references;
BFAR Caraga price-monitoring records may supplement fish-related context
where applicable.**

# 11. What Makes PriceSense CARCANMADCARLAN Different

PriceSense CARCANMADCARLAN is intentionally positioned as more than a
CRUD application and more than a dashboard. Its value comes from
converting local historical price records into explainable analytics
that show how commodity prices move across five neighboring
municipalities over time.

| **Historical Records** | **Patterns**             | **Comparisons**        |
|------------------------|--------------------------|------------------------|
| **Anomalies**          | **Seasonality**          | **Volatility**         |
| **Price Pressure**     | **Short-Term Forecasts** | **Useful Information** |

**Original simplified flow:** Dataset → Charts → External AI API → Text

**Recommended flow:** Dataset → Historical Repository → Analytics →
Patterns → Anomalies → Forecasts → Explainable Insights

# 12. Scope and Short-Period Development Feasibility

The CARCANMADCARLAN scope makes the project more manageable because the
geographic coverage is fixed to five municipalities. For a short
development period, the project should be delivered as a focused MVP:
prioritize reliable data ingestion, historical exploration, trend
calculations, municipality comparison, volatility/anomaly indicators,
and simple short-term forecasting. Avoid adding complex machine
learning, real-time scraping, or too many external integrations during
the initial build.

## 12.1 Recommended MVP Scope

- Five municipalities only: Carrascal, Cantilan, Madrid, Carmen, and
  Lanuza.

- Start with a controlled list of approximately 10–30 commonly monitored
  commodities, then expand later.

- CSV / Excel import with validation and duplicate prevention.

- Historical price explorer with municipality and date filters.

- Month-to-month and year-over-year trend analytics.

- Cross-municipality commodity comparison.

- Basic volatility and abnormal-change detection.

- Simple one- to three-period statistical forecasting only when enough
  historical observations exist.

- Dashboard summaries and exportable analytical views.

## 12.2 Defer Until After the MVP

- Automated web scraping or complex API synchronization.

- Machine-learning forecasting models.

- Barangay-level expansion unless reliable source data already exists.

- Real-time alerts, mobile applications, and advanced notification
  workflows.

- Expansion outside CARCANMADCARLAN.

> Critical feasibility condition: the project is technically very
> feasible in a short period if the client can provide usable
> historical/local price records early. If municipality-level historical
> data is incomplete, the system can still launch with the available
> records and begin building a stronger local history through future
> imports; however, analytics and forecasting must only be shown where
> sufficient data exists.

| **Area**                | **Complexity** | **Implementation Focus**                                                                                             |
|-------------------------|----------------|----------------------------------------------------------------------------------------------------------------------|
| Database                | Low–Moderate   | Historical schema, indexing, aggregation, efficient filtering                                                        |
| Data ingestion          | Moderate       | Validation, normalization, duplicate prevention, provenance                                                          |
| Analytics               | Moderate       | Percent changes, rolling metrics, seasonality, volatility, anomaly rules                                             |
| Forecasting             | Moderate       | Short-term statistical methods; no complex ML required                                                               |
| Dashboard               | Moderate       | Charts, filters, comparisons, drill-down views                                                                       |
| CRUD                    | Low            | Supportive administration only; not the main project value                                                           |
| Local data availability | Key dependency | Secure historical or ongoing municipality/market records early; forecasting only where sufficient observations exist |

Estimated overall difficulty: 2.5–3/5 for the recommended MVP, assuming
the local dataset is available in a usable format. The biggest project
risk is not the analytics code; it is obtaining enough consistent
municipality-level historical price records. The full feature set
remains around 3/5 and can be expanded after the MVP.

# 13. Final Project Title

| PriceSense CARCANMADCARLAN: Historical Commodity Price Intelligence and Forecasting Platform |
|----------------------------------------------------------------------------------------------|

Positioning statement: A focused, expandable commodity price
intelligence platform for CARCANMADCARLAN that turns local price records
into transparent trends, municipality comparisons, anomalies, volatility
measures, and practical short-term forecasts.
