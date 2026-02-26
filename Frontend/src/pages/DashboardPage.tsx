import { useEffect, useMemo, useState } from 'react'
import { getDeviceId, getLatestReading } from '../api'
import { MetricCard } from '../components/MetricCard'
import type { Reading } from '../types'

const REFRESH_MS = 10000

function formatTime(iso: string): string {
  return new Date(iso).toLocaleString()
}

function co2Status(co2: number): string {
  if (co2 < 800) return 'Great'
  if (co2 < 1000) return 'Good'
  if (co2 < 1400) return 'Elevated'
  return 'High - ventilate room'
}

export function DashboardPage() {
  const [reading, setReading] = useState<Reading | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)

  const deviceId = useMemo(() => getDeviceId(), [])

  useEffect(() => {
    let mounted = true

    async function fetchLatest() {
      try {
        const latest = await getLatestReading(deviceId)
        if (!mounted) return
        setReading(latest)
        setError(null)
      } catch (err) {
        if (!mounted) return
        setError(err instanceof Error ? err.message : 'Failed to load data')
      } finally {
        if (mounted) setLoading(false)
      }
    }

    fetchLatest()
    const timer = setInterval(fetchLatest, REFRESH_MS)

    return () => {
      mounted = false
      clearInterval(timer)
    }
  }, [deviceId])

  return (
    <section>
      <header className="page-header">
        <h1>AirChecker Dashboard</h1>
        <p>Live values for <strong>{deviceId}</strong> (auto-refresh every 10s)</p>
      </header>

      {loading ? <p className="status">Loading latest reading...</p> : null}
      {error ? <p className="status error">{error}</p> : null}

      {reading ? (
        <>
          <div className="metrics-grid">
            <MetricCard label="CO2" value={`${reading.co2_ppm} ppm`} hint={co2Status(reading.co2_ppm)} />
            <MetricCard label="Temperature" value={`${reading.temperature_c.toFixed(2)} C`} />
            <MetricCard label="Humidity" value={`${reading.humidity_rh.toFixed(2)} %`} />
          </div>

          <div className="panel">
            <h2>Latest sample</h2>
            <p><strong>Sensor timestamp:</strong> {formatTime(reading.timestamp)}</p>
            <p><strong>Received by API:</strong> {formatTime(reading.created_at)}</p>
          </div>
        </>
      ) : null}
    </section>
  )
}
