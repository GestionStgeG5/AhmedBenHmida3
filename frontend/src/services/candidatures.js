import api from './api'

export function getCandidatures() {
  return api.get('/candidatures')
}

export function createCandidature(payload) {
  return api.post('/candidatures', payload)
}

export function updateCandidatureStatut(id, statut) {
  return api.put(`/candidatures/${id}/statut`, { statut })
}
