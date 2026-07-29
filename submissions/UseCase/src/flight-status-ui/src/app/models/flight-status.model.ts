export interface FlightStatusResult {
  flightNumber: string;
  date: string;
  unifiedStatus: 'OnTime' | 'Delayed' | 'Cancelled' | 'Diverted' | 'Unknown';
  message?: string;
  scheduledDepartureUtc?: string;
  actualDepartureUtc?: string;
  scheduledArrivalUtc?: string;
  actualArrivalUtc?: string;
  terminal?: string;
  gate?: string;
  delayReason?: string;
  sourceProvider?: string;
  sourceTimestampUtc?: string;
}
