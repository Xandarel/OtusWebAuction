import {type ChangeEvent, type SubmitEvent, useEffect, useState} from "react";
import {useLocation, useParams} from "react-router";
import Alert from "react-bootstrap/Alert";
import Card from "react-bootstrap/Card";
import Col from "react-bootstrap/Col";
import Container from "react-bootstrap/Container";
import Row from "react-bootstrap/Row";
import {apiFetch, apiUrl, readErrorMessage} from "../api.ts";
import {type LotDto} from "../interfaces/LotInterface.ts";
import Button from "react-bootstrap/Button";
import Form from "react-bootstrap/Form";

const priceFormat = new Intl.NumberFormat('ru-RU', {
    minimumFractionDigits: 0,
    maximumFractionDigits: 2,
});

function formatPrice(value: number | null): string {
    return value === null ? '—' : `${priceFormat.format(value)}\u00a0₽`;
}

function lotFromState(state: unknown, id: string | undefined): LotDto | null {
    if (id === undefined || typeof state !== 'object' || state === null) {
        return null;
    }

    const lot = state as LotDto;
    if (typeof lot.id !== 'number' || String(lot.id) !== id) {
        return null;
    }

    return lot;
}

function LotPage() {
    const {id} = useParams();
    const location = useLocation();
    const passedLot = lotFromState(location.state, id);
    const [fetchedLot, setFetchedLot] = useState<LotDto | null>(null);
    const [error, setError] = useState<string | null>(null);
    const [loading, setLoading] = useState(passedLot === null);
    const [bet, setBet] = useState<number>(0);

    const lot = passedLot ?? fetchedLot;



    async function CreateBet(event: SubmitEvent<HTMLFormElement>): Promise<void>
    {
        event.preventDefault();

        const response = await apiFetch('/Bet/CreateBet', {
            method: 'POST',
            body: JSON.stringify({
                lotId: Number(id),
                amountRate: bet,
            }),
        });
        if (!response.ok) {
            setError(await readErrorMessage(response, 'Не удалось сделать ставку'));
            return;
        }
    }

    useEffect(() => {
        if (id === undefined || passedLot !== null) {
            return;
        }

        let cancelled = false;

        async function loadLot() {
            try {
                setLoading(true);
                setError(null);
                const response = await apiFetch(`/Lot/GetLot/${id}`);
                if (!response.ok) {
                    if (!cancelled) {
                        setFetchedLot(null);
                        setError(await readErrorMessage(response, 'Не удалось загрузить лот'));
                    }
                    return;
                }

                const data: LotDto = await response.json();
                setBet((data.currentPrice ?? 0) + (data.minStep ?? 1))
                if (!cancelled) {
                    setFetchedLot(data);
                }
            } catch {
                if (!cancelled) {
                    setFetchedLot(null);
                    setError('Сервер недоступен');
                }
            } finally {
                if (!cancelled) {
                    setLoading(false);
                }
            }
        }

        void loadLot();

        return () => {
            cancelled = true;
        };
    }, [id, passedLot]);

    if (id === undefined) {
        return <Alert variant="danger">Лот не найден</Alert>;
    }

    if (passedLot === null && loading) {
        return <p className="lot-status">Загрузка...</p>;
    }

    if (error !== null) {
        return <Alert variant="danger">{error}</Alert>;
    }

    if (lot === null) {
        return <Alert variant="danger">Лот не найден</Alert>;
    }
    function handleChange(event: ChangeEvent<HTMLInputElement>) {
        const value = event.target.value;
        setBet(Number(value));
    }


    return (
        <Container>
            <Card className="lot-page-card">
                <Row className="g-0">
                    {lot.coverImageUrl !== null && (
                        <Col md={6}>
                            <div className="lot-media">
                                <img src={apiUrl(lot.coverImageUrl)} alt={lot.name ?? 'Лот'} />
                            </div>
                        </Col>
                    )}
                    <Col md={lot.coverImageUrl !== null ? 6 : 12}>
                        <Card.Body>
                            <div className="lot-bid">{formatPrice(lot.currentPrice ?? lot.startPrice )}</div>
                            <Card.Title as="h1">{lot.name ?? 'Без названия'}</Card.Title>
                            {lot.description !== null && (
                                <Card.Text>{lot.description}</Card.Text>
                            )}
                            <p className="mb-2"><strong>Статус:</strong> {lot.status}</p>
                            <p className="mb-2"><strong>Текущая ставка:</strong> {lot.currentPrice ?? 0}</p>
                            <p className="mb-2"><strong>Цена выкупа:</strong> {formatPrice(lot.buyoutPrice)}</p>
                            <p className="mb-2"><strong>Минимальный шаг:</strong> {formatPrice(lot.minStep)}</p>
                            {lot.endAt !== null && (
                                <p className="mb-0">
                                    <strong>Окончание торгов:</strong> {new Date(lot.endAt).toLocaleString('ru-RU')}
                                </p>
                            )}
                            <Form noValidate onSubmit={CreateBet}>
                                <Form.Group className="mb-3" controlId="form-start-price">
                                    <Form.Label>Поставить</Form.Label>
                                    <Form.Control
                                        type="number"
                                        min={0}
                                        step={lot.minStep ?? 1}
                                        name="userBet"
                                        onChange={handleChange}
                                        value={bet}
                                    />
                                    <Form.Control.Feedback type="invalid">
                                        {error}
                                    </Form.Control.Feedback>
                                </Form.Group>
                                <Button variant="outline-secondary" name="bet" type="submit">
                                    Поставить
                                </Button>
                            </Form>
                        </Card.Body>
                    </Col>
                </Row>
            </Card>
            {lot.images.length > 0 && (
                <Row className="g-3 mt-3">
                    {lot.images.map(image => (
                        <Col key={image.id} xs={6} md={4}>
                            <Card>
                                <div className="lot-media">
                                    <img src={apiUrl(image.url)} alt="" />
                                </div>
                            </Card>
                        </Col>
                    ))}
                </Row>
            )}
        </Container>
    );
}

export default LotPage;
