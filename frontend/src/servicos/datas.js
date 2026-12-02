// Funções de data e hora usadas pelos formulários (F1: saíram da NovaTarefaView).
// Todas trabalham no horário local do navegador.

// Data no formato do campo de data do navegador (aaaa-mm-dd).
export function dataTexto(data) {
  const ano = data.getFullYear()
  const mes = String(data.getMonth() + 1).padStart(2, '0')
  const dia = String(data.getDate()).padStart(2, '0')
  return `${ano}-${mes}-${dia}`
}

// Hora no formato do campo de hora (hh:mm).
export function horaTexto(data) {
  return `${String(data.getHours()).padStart(2, '0')}:${String(data.getMinutes()).padStart(2, '0')}`
}

// Data de daqui a "dias" dias, no formato aaaa-mm-dd.
export function daquiA(dias) {
  const data = new Date()
  data.setDate(data.getDate() + dias)
  return dataTexto(data)
}

// Transforma o que a pessoa digitou em hh:mm (ex.: "1800" vira "18:00").
export function digitosParaHora(texto) {
  const digitos = texto.replace(/\D/g, '').slice(0, 4)
  return digitos.length > 2 ? `${digitos.slice(0, 2)}:${digitos.slice(2)}` : digitos
}

export function horaValida(texto) {
  if (!/^\d{2}:\d{2}$/.test(texto)) return false
  const [h, m] = texto.split(':').map(Number)
  return h <= 23 && m <= 59
}

// aaaa-mm-dd para dd/mm/aaaa.
export function dataCurta(texto) {
  const [ano, mes, dia] = texto.split('-')
  return `${dia}/${mes}/${ano}`
}
