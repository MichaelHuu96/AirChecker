import { useEffect, useMemo, useState } from 'react'
import { getDeviceId, getHistory } from '../api'
import type { Reading } from '../types'
import {
  CartesianGrid,
  Legend,
  Line,
  LineChart,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from 'recharts'

function formatTime(iso: string): string {
  return new Date(iso).toLocaleString()
}

export function HistoryPage() {
  const [readings, setReadings] = useState<Reading[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const deviceId = useMemo(() => getDeviceId(), [])

  useEffect(() => {
    let mounted = true
    async function fetchHistory() {
      try {
        const data = await getHistory(deviceId, 200)
        if (!mounted) return
        setReadings(data.readings)
        setError(null)
      } catch (err) {
        if (!mounted) return
        setError(err instanceof Error ? err.message : 'Failed to load history')
      } finally {
        if (mounted) setLoading(false)
      }
    }

    fetchHistory()
    return () => {
      mounted = false
    }
  }, [deviceId])

  const summary = useMemo(() => {
    if (readings.length === 0) {
      return null
    }
    const co2Values = readings.map((r) => r.co2_ppm)
    const tempValues = readings.map((r) => r.temperature_c)
    const humidityValues = readings.map((r) => r.humidity_rh)

    const avg = (arr: number[]) => arr.reduce((a, b) => a + b, 0) / arr.length
    return {
      co2Min: Math.min(...co2Values),
      co2Max: Math.max(...co2Values),
      co2Avg: avg(co2Values),
      tempAvg: avg(tempValues),
      humidityAvg: avg(humidityValues),
    }
  }, [readings])

  const chartData = useMemo(
    () =>
      [...readings]
        .reverse()
        .map((r) => ({
          time: new Date(r.timestamp).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' }),
          co2: r.co2_ppm,
          temperature: Number(r.temperature_c.toFixed(2)),
          humidity: Number(r.humidity_rh.toFixed(2)),
        })),
    [readings],
  )

  return (
    <section>
      <header className="page-header">
        <h1>History</h1>
        <p>Recent readings for <strong>{deviceId}</strong></p>
      </header>

      {loading ? <p className="status">Loading history...</p> : null}
      {error ? <p className="status error">{error}</p> : null}

      {summary ? (
        <div className="panel">
          <h2>Trend summary (last {readings.length} samples)</h2>
          <div className="summary-grid">
            <p><strong>CO2 min:</strong> {summary.co2Min} ppm</p>
            <p><strong>CO2 max:</strong> {summary.co2Max} ppm</p>
            <p><strong>CO2 avg:</strong> {summary.co2Avg.toFixed(1)} ppm</p>
            <p><strong>Temp avg:</strong> {summary.tempAvg.toFixed(2)} C</p>
            <p><strong>Humidity avg:</strong> {summary.humidityAvg.toFixed(2)} %</p>
          </div>
        </div>
      ) : null}

      <div className="panel">
        <h2>History graph</h2>
        <div className="chart-wrap">
          <ResponsiveContainer width="100%" height={340}>
            <LineChart data={chartData}>
              <CartesianGrid strokeDasharray="3 3" stroke="#273653" />
              <XAxis dataKey="time" tick={{ fill: '#b5c5de', fontSize: 12 }} />
              <YAxis yAxisId="left" tick={{ fill: '#b5c5de', fontSize: 12 }} />
              <YAxis yAxisId="right" orientation="right" tick={{ fill: '#b5c5de', fontSize: 12 }} />
              <Tooltip />
              <Legend />
              <Line yAxisId="left" type="monotone" dataKey="co2" name="CO2 (ppm)" stroke="#7ea6ff" dot={false} />
              <Line
                yAxisId="right"
                type="monotone"
                dataKey="temperature"
                name="Temp (C)"
                stroke="#ffb86b"
                dot={false}
              />
              <Line
                yAxisId="right"
                type="monotone"
                dataKey="humidity"
                name="Humidity (%)"
                stroke="#78e0c2"
                dot={false}
              />
            </LineChart>
          </ResponsiveContainer>
        </div>
      </div>

      <div className="panel">
        <h2>Raw history</h2>
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Time</th>
                <th>CO2 (ppm)</th>
                <th>Temp (C)</th>
                <th>Humidity (%)</th>
              </tr>
            </thead>
            <tbody>
              {readings.map((r) => (
                <tr key={r.id}>
                  <td>{formatTime(r.timestamp)}</td>
                  <td>{r.co2_ppm}</td>
                  <td>{r.temperature_c.toFixed(2)}</td>
                  <td>{r.humidity_rh.toFixed(2)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>
    </section>
  )
}
