import axios from 'axios';
import { ApplicationRequest, ApplicationResponse } from '../types';

const API_BASE_URL = process.env.REACT_APP_API_URL || 'https://localhost:7000/api';

const apiClient = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    'Content-Type': 'application/json',
  },
});
