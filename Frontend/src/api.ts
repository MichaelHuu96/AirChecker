import type { HistoryResponse, Reading } from './types'

const API_BASE = import.meta.env.VITE_API_BASE ?? 'http://localhost:8000'
const DEFAULT_DEVICE_ID = import.meta.env.VITE_DEVICE_ID ?? 'esp32-room-1'

export function getDeviceId(): string {
  return DEFAULT_DEVICE_ID
}

export async function getLatestReading(deviceId = DEFAULT_DEVICE_ID): Promise<Reading> {
  const url = `${API_BASE}/readings/latest?device_id=${encodeURIComponent(deviceId)}`
  const response = await fetch(url)
  if (!response.ok) {
    throw new Error(`Failed to fetch latest reading (${response.status})`)
  }
  return response.json() as Promise<Reading>
}

export async function getHistory(deviceId = DEFAULT_DEVICE_ID, limit = 200): Promise<HistoryResponse> {
  const url = `${API_BASE}/readings?device_id=${encodeURIComponent(deviceId)}&limit=${limit}`
  const response = await fetch(url)
  if (!response.ok) {
    throw new Error(`Failed to fetch history (${response.status})`)
  }
  return response.json() as Promise<HistoryResponse>
}
