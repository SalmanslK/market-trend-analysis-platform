import axios from 'axios'
import { PaperTrading } from '../types/marketData'

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || '/api'

const api = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    'Content-Type': 'application/json',
  },
})

export const paperTradingApi = {
  /** The pretend account that follows the steady signal, against holding the KMI-30 */
  get: async (): Promise<PaperTrading> => {
    const response = await api.get<PaperTrading>('/paper-trading')
    return response.data
  },

  /** Changes the cost of later trades, in percent */
  setFee: async (feePercent: number): Promise<void> => {
    await api.put('/paper-trading/fee', { feePercent })
  },
}
