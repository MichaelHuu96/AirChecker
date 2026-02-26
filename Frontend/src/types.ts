export type Reading = {
  id: number
  device_id: string
  co2_ppm: number
  temperature_c: number
  humidity_rh: number
  timestamp: string
  created_at: string
}

export type HistoryResponse = {
  device_id: string
  count: number
  readings: Reading[]
}
